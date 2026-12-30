using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>대기실의 방 설정 변경 버튼과 팝업. 방장에게만 버튼이 보인다. 저장을 눌러야 바뀐다.</summary>
public class RoomSettingsUI : MonoBehaviour
{
    [Tooltip("방 설정 변경 버튼. 방장에게만 보인다")]
    [SerializeField] private Button _openButton;

    [Tooltip("팝업 전체. 뒤쪽 화면을 가리는 어두운 배경도 들어 있다. 저장하는 동안 버튼을 한꺼번에 잠근다")]
    [SerializeField] private CanvasGroup _popup;

    [Tooltip("방 제목 입력칸")]
    [SerializeField] private InputField _titleInput;

    [Header("맵")]
    [Tooltip("이전 맵 버튼")]
    [SerializeField] private Button _previousMapButton;
    [Tooltip("다음 맵 버튼")]
    [SerializeField] private Button _nextMapButton;
    [Tooltip("맵 이름 글자")]
    [SerializeField] private Text _mapText;
    [Tooltip("맵 그림이 나오는 칸")]
    [SerializeField] private Image _mapImage;
    [Tooltip("맵 그림. 순서가 맵 번호 1~3과 같다 (놀이공원, 채굴장, 페인트공장)")]
    [SerializeField] private Sprite[] _mapSprites;

    [Header("아이템전 / 노템전")]
    [Tooltip("좌우 화살표 버튼. 둘 중 하나라 어느 쪽을 눌러도 바뀐다")]
    [SerializeField] private Button[] _itemButtons;
    [Tooltip("아이템 여부 글자")]
    [SerializeField] private Text _itemText;

    [Header("개인전 / 팀전")]
    [Tooltip("좌우 화살표 버튼. 둘 중 하나라 어느 쪽을 눌러도 바뀐다")]
    [SerializeField] private Button[] _modeButtons;
    [Tooltip("모드 글자")]
    [SerializeField] private Text _modeText;

    [Header("아래쪽")]
    [Tooltip("실패 안내와 기다리는 중 글자")]
    [SerializeField] private Text _messageText;
    [Tooltip("저장 버튼")]
    [SerializeField] private Button _saveButton;
    [Tooltip("저장하지 않고 닫는 버튼들 (취소, X)")]
    [SerializeField] private Button[] _closeButtons;

    private int _mapNumber;
    private bool _hasItems;
    private RoomMode _mode;

    private void Awake()
    {
        _titleInput.characterLimit = RoomSettings.MaxTitleLength;
        _openButton.onClick.AddListener(Open);
        _previousMapButton.onClick.AddListener(() => ChangeMap(-1));
        _nextMapButton.onClick.AddListener(() => ChangeMap(1));
        foreach (Button button in _itemButtons) button.onClick.AddListener(ToggleItems);
        foreach (Button button in _modeButtons) button.onClick.AddListener(ToggleMode);
        _saveButton.onClick.AddListener(Save);
        foreach (Button button in _closeButtons) button.onClick.AddListener(Close);
    }

    private void OnEnable()
    {
        RoomService.OnRoomChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => RoomService.OnRoomChanged -= Refresh;

    private void Refresh() =>
        _openButton.gameObject.SetActive(RoomService.IsInRoom && NetworkManager.Singleton.IsHost);

    // 지금 방 설정을 채워서 연다.
    private void Open()
    {
        RoomSettings settings = RoomService.Settings;
        _titleInput.text = settings.Title;
        _messageText.text = string.Empty;
        _mapNumber = settings.MapNumber;
        _hasItems = settings.HasItems;
        _mode = settings.Mode;
        ShowChoices();
        _popup.interactable = true;
        _popup.gameObject.SetActive(true);
    }

    private void Close() => _popup.gameObject.SetActive(false);

    private void ChangeMap(int step)
    {
        // 처음과 끝을 이어서 돌린다. 맵 번호는 1부터다.
        _mapNumber = (_mapNumber - 1 + step + RoomSettings.MapCount) % RoomSettings.MapCount + 1;
        ShowChoices();
    }

    private void ToggleItems()
    {
        _hasItems = !_hasItems;
        ShowChoices();
    }

    private void ToggleMode()
    {
        _mode = _mode == RoomMode.Solo ? RoomMode.Team : RoomMode.Solo;
        ShowChoices();
    }

    private void ShowChoices()
    {
        _mapText.text = RoomSettings.GetMapName(_mapNumber);
        _mapImage.sprite = _mapSprites[_mapNumber - 1];
        _itemText.text = _hasItems ? "아이템전" : "노템전";
        _modeText.text = _mode == RoomMode.Solo ? "개인전" : "팀전";
    }

    // 접속 예외는 RoomService가 false로 바꿔 주므로 여기서 다시 잡지 않는다.
    private async void Save()
    {
        if (BannedWords.IsIn(_titleInput.text))
        {
            _messageText.text = BannedWords.TitleMessage;
            return;
        }

        _popup.interactable = false;
        _messageText.text = "저장하는 중...";

        bool isSaved = await RoomSlots.Instance.ChangeSettingsAsync(
            new RoomSettings(_titleInput.text, _mapNumber, _mode, _hasItems));

        // 기다리는 동안 접속이 끊겨 씬이 바뀌었을 수 있다.
        if (this == null) return;
        if (isSaved)
        {
            Close();
            return;
        }
        _messageText.text = "저장하지 못했어요. 잠시 뒤에 다시 눌러 주세요";
        _popup.interactable = true;
    }
}
