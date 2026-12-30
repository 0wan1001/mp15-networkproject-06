using UnityEngine;
using UnityEngine.UI;

/// <summary>방 만들기 팝업. 고른 값으로 RoomService에 방을 만들어 달라고 한다. LobbyUI가 연다.</summary>
public class CreateRoomPopup : MonoBehaviour
{
    [Tooltip("팝업 전체. 처리 중에 버튼을 한꺼번에 잠근다")]
    [SerializeField] private CanvasGroup _group;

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
    [Tooltip("실패 이유와 기다리는 중 글자")]
    [SerializeField] private Text _messageText;
    [Tooltip("방 생성 버튼")]
    [SerializeField] private Button _createButton;
    [Tooltip("취소 버튼")]
    [SerializeField] private Button _cancelButton;

    private int _mapNumber;
    private bool _hasItems;
    private RoomMode _mode;

    private void Awake()
    {
        _titleInput.characterLimit = RoomSettings.MaxTitleLength;
        _previousMapButton.onClick.AddListener(() => ChangeMap(-1));
        _nextMapButton.onClick.AddListener(() => ChangeMap(1));
        foreach (Button button in _itemButtons) button.onClick.AddListener(ToggleItems);
        foreach (Button button in _modeButtons) button.onClick.AddListener(ToggleMode);
        _createButton.onClick.AddListener(Create);
        _cancelButton.onClick.AddListener(() => gameObject.SetActive(false));
    }

    /// <summary>처음 값으로 팝업을 연다.</summary>
    public void Open()
    {
        _titleInput.text = string.Empty;
        _messageText.text = string.Empty;
        _mapNumber = 1;
        _hasItems = true;
        _mode = RoomMode.Solo;
        ShowChoices();
        gameObject.SetActive(true);
    }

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

    // 접속 예외는 RoomService가 결과 값으로 바꿔 주므로 여기서 다시 잡지 않는다.
    private async void Create()
    {
        if (BannedWords.IsIn(_titleInput.text))
        {
            _messageText.text = BannedWords.TitleMessage;
            return;
        }

        _group.interactable = false;
        _messageText.text = "방 만드는 중...";

        RoomResult result = await RoomService.CreateAsync(new RoomSettings(_titleInput.text, _mapNumber, _mode, _hasItems));

        // 성공하면 대기실로 넘어갈 때까지 잠가 둔다. 기다리는 동안 씬이 바뀌었을 수도 있다.
        if (this == null || result == RoomResult.Success) return;
        _messageText.text = RoomService.GetMessage(result);
        _group.interactable = true;
    }
}
