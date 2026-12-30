using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>대기실 슬롯 한 칸. 맡은 번호의 값을 RoomSlots에서 읽어 보여 준다. 칸마다 하나씩 붙인다.</summary>
public class RoomSlotUI : MonoBehaviour
{
    // 순서가 CharacterType과 같다.
    private static readonly string[] CharacterNames = { "블레이즈", "닥터 스플래시", "헥스", "글리치" };

    [Tooltip("보여 줄 플레이어 번호 (1~4)")]
    [Range(1, PlayerNumbers.MaxPlayers)]
    [SerializeField] private int _number = 1;

    [Header("카드")]
    [Tooltip("카드 바탕")]
    [SerializeField] private Image _card;
    [Tooltip("빈 칸 그림")]
    [SerializeField] private Sprite _emptyCard;
    [Tooltip("다른 사람 칸 그림")]
    [SerializeField] private Sprite _normalCard;
    [Tooltip("내 칸 그림")]
    [SerializeField] private Sprite _mineCard;
    [Tooltip("빈 칸일 때만 켜는 부분")]
    [SerializeField] private GameObject _emptyContent;
    [Tooltip("사람이 있을 때만 켜는 부분")]
    [SerializeField] private GameObject _content;

    [Header("내용")]
    [Tooltip("발밑 원. 페인트 색을 입힌다")]
    [SerializeField] private Image _footCircle;
    [Tooltip("닉네임 글자")]
    [SerializeField] private Text _nameText;
    [Tooltip("닉네임 버튼. 누르면 그 사람의 프로필 팝업이 열린다")]
    [SerializeField] private Button _nameButton;
    [Tooltip("유저 프로필 팝업")]
    [SerializeField] private UserProfilePopup _profilePopup;
    [Tooltip("캐릭터를 안 골랐을 때 켜는 ? 그림")]
    [SerializeField] private GameObject _unknownCharacter;
    [Tooltip("고른 캐릭터가 보이는 그림. 무대를 찍은 RenderTexture에서 내 자리만 보여 준다")]
    [SerializeField] private RawImage _character;
    [Tooltip("캐릭터를 세우는 무대")]
    [SerializeField] private RoomCharacterStage _stage;
    [Tooltip("고른 캐릭터 이름")]
    [SerializeField] private Text _characterText;

    [Header("캐릭터 선택")]
    [Tooltip("이전 캐릭터 버튼. 내 칸에서 준비하기 전에만 켠다")]
    [SerializeField] private Button _previousButton;
    [Tooltip("다음 캐릭터 버튼. 내 칸에서 준비하기 전에만 켠다")]
    [SerializeField] private Button _nextButton;

    [Header("태그")]
    [Tooltip("방장 태그")]
    [SerializeField] private GameObject _hostTag;
    [Tooltip("나 태그")]
    [SerializeField] private GameObject _mineTag;
    [Tooltip("팀 태그. 개인전이면 끈다")]
    [SerializeField] private GameObject _teamTag;
    [Tooltip("팀 글자")]
    [SerializeField] private Text _teamText;
    [Tooltip("상태 태그 바탕")]
    [SerializeField] private Image _stateTag;
    [Tooltip("준비 전 태그 그림")]
    [SerializeField] private Sprite _waitingTag;
    [Tooltip("준비 완료 태그 그림")]
    [SerializeField] private Sprite _readyTag;
    [Tooltip("상태 글자")]
    [SerializeField] private Text _stateText;

    /// <summary>화면에 보일 캐릭터 이름. 안 골랐으면 빈 글자다.</summary>
    public static string GetCharacterName(CharacterType character) =>
        character == CharacterType.None ? string.Empty : CharacterNames[(int)character - 1];

    private void Awake()
    {
        _previousButton.onClick.AddListener(() => ChangeCharacter(-1));
        _nextButton.onClick.AddListener(() => ChangeCharacter(1));
        _nameButton.onClick.AddListener(OpenProfile);
    }

    private void OnEnable()
    {
        RoomSlots.OnChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => RoomSlots.OnChanged -= Refresh;

    private void Refresh()
    {
        // 참가자는 대기실이 열린 뒤에 슬롯이 올 수 있다. 오면 OnChanged로 다시 불린다.
        RoomSlots slots = RoomSlots.Instance;
        RoomSlot slot = default;
        bool hasPlayer = slots != null && slots.TryGetSlot(_number, out slot);
        _content.SetActive(hasPlayer);
        _emptyContent.SetActive(!hasPlayer);
        _stage.Show(_number, slot.Character, slot.IsReady);
        if (!hasPlayer)
        {
            _card.sprite = _emptyCard;
            return;
        }

        PlayerNumbers numbers = PlayerNumbers.Instance;
        bool isMine = numbers.LocalNumber == _number;
        bool isHost = numbers.GetNumber(NetworkManager.ServerClientId) == _number;
        bool hasCharacter = slot.Character != CharacterType.None;

        _card.sprite = isMine ? _mineCard : _normalCard;
        _footCircle.color = slots.GetColor(slot);
        _nameText.text = slot.Nickname.ToString();
        _unknownCharacter.SetActive(!hasCharacter);
        _character.gameObject.SetActive(hasCharacter);
        _characterText.text = GetCharacterName(slot.Character);
        _previousButton.gameObject.SetActive(isMine && !slot.IsReady);
        _nextButton.gameObject.SetActive(isMine && !slot.IsReady);

        _hostTag.SetActive(isHost);
        _mineTag.SetActive(isMine);
        _teamTag.SetActive(slot.Team != 0);
        _teamText.text = $"{slot.Team}팀";
        _stateTag.sprite = slot.IsReady ? _readyTag : _waitingTag;
        _stateText.text = GetStateText(slot, isHost, hasCharacter);
    }

    private void OpenProfile()
    {
        if (RoomSlots.Instance.TryGetSlot(_number, out RoomSlot slot)) _profilePopup.Open(slot);
    }

    // 아직 안 골랐으면 다음은 첫 번째, 이전은 마지막 캐릭터다.
    private void ChangeCharacter(int step)
    {
        if (!RoomSlots.Instance.TryGetSlot(_number, out RoomSlot slot)) return;

        int count = CharacterNames.Length;
        int index = slot.Character == CharacterType.None && step < 0 ? 0 : (int)slot.Character - 1;
        index = (index + step + count) % count;
        RoomSlots.Instance.RequestCharacter((CharacterType)(index + 1));
    }

    private static string GetStateText(RoomSlot slot, bool isHost, bool hasCharacter)
    {
        if (!hasCharacter) return "캐릭터 고르는 중";
        if (isHost) return "시작 대기";
        return slot.IsReady ? "준비 완료" : "준비 전";
    }
}
