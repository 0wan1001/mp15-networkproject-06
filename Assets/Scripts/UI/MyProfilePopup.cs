using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>내 프로필 팝업. 대표 캐릭터, 닉네임, 한 줄 소개를 바꾸고 전적을 본다. 저장을 눌러야 바뀐다. LobbyProfileUI가 연다.</summary>
public class MyProfilePopup : MonoBehaviour
{
    private const int StageSpot = 1; // 무대의 자리 번호. 로비 무대에는 한 자리뿐이다
    private const string EmptyRecord = "-";

    [Tooltip("팝업 전체. 저장하는 동안 버튼을 한꺼번에 잠근다")]
    [SerializeField] private CanvasGroup _group;

    [Tooltip("바꿀 수 있는 부분. 못 불러왔거나 로그인하지 않았으면 잠근다")]
    [SerializeField] private CanvasGroup _form;

    [Header("대표 캐릭터")]
    [Tooltip("얼굴 버튼. 순서가 CharacterType과 같다 (블레이즈, 닥터 스플래시, 헥스, 글리치)")]
    [SerializeField] private Button[] _characterButtons;
    [Tooltip("고른 얼굴에만 켜는 테두리. 순서는 위와 같다")]
    [SerializeField] private GameObject[] _selectedFrames;
    [Tooltip("고른 캐릭터 이름")]
    [SerializeField] private Text _characterText;
    [Tooltip("캐릭터를 세우는 무대")]
    [SerializeField] private RoomCharacterStage _stage;

    [Header("닉네임과 소개")]
    [Tooltip("닉네임 입력칸")]
    [SerializeField] private InputField _nicknameInput;
    [Tooltip("내 #숫자 글자. 친구가 나를 찾을 때 쓴다")]
    [SerializeField] private Text _numberText;
    [Tooltip("한 줄 소개 입력칸")]
    [SerializeField] private InputField _introInput;

    [Header("전적")]
    [Tooltip("승 글자")]
    [SerializeField] private Text _winsText;
    [Tooltip("패 글자")]
    [SerializeField] private Text _lossesText;
    [Tooltip("승률 글자")]
    [SerializeField] private Text _winRateText;
    [Tooltip("판 수 글자")]
    [SerializeField] private Text _gamesText;
    [Tooltip("누적 스코어 글자")]
    [SerializeField] private Text _totalScoreText;

    [Header("아래쪽")]
    [Tooltip("기다리는 중이거나 저장할 수 없는 이유")]
    [SerializeField] private Text _messageText;
    [Tooltip("저장 버튼")]
    [SerializeField] private Button _saveButton;
    [Tooltip("저장하지 않고 닫는 버튼들 (취소, X)")]
    [SerializeField] private Button[] _closeButtons;
    [Tooltip("저장 실패를 알리는 안내 팝업")]
    [SerializeField] private NoticePopup _noticePopup;

    private CharacterType _character;

    /// <summary>저장했을 때 (저장한 프로필)</summary>
    public event Action<PlayerProfileData> OnSaved;

    /// <summary>팝업을 닫았을 때. 저장했으면 OnSaved 다음에 불린다.</summary>
    public event Action OnClosed;

    private void Awake()
    {
        _nicknameInput.characterLimit = PlayerAccount.MaxNicknameLength;
        _introInput.characterLimit = PlayerProfile.MaxIntroLength;
        for (int i = 0; i < _characterButtons.Length; i++)
        {
            CharacterType character = (CharacterType)(i + 1);
            _characterButtons[i].onClick.AddListener(() => SelectCharacter(character));
        }
        _saveButton.onClick.AddListener(Save);
        foreach (Button button in _closeButtons) button.onClick.AddListener(Close);
    }

    private void OnEnable()
    {
        FriendService.OnChanged += ShowNumber;
        ShowNumber();
    }

    private void OnDisable() => FriendService.OnChanged -= ShowNumber;

    /// <summary>내용을 비우고 잠근 채로 연다. 내용은 Show로 채운다.</summary>
    public void Open()
    {
        gameObject.SetActive(true);
        Fill(PlayerProfile.CreateDefault(PlayerAccount.Nickname), null);
        SetEditable(false, "불러오는 중...");
        // 엔터키가 뒤쪽 버튼에 들어가지 않게 한다. 엔터키로 저장도 된다.
        _saveButton.Select();
    }

    /// <summary>불러온 내용을 보여 준다. 못 불러온 것이 있으면 null이다. 그때는 저장된 값을 덮어쓰지 않게 잠가 둔다.</summary>
    public void Show(PlayerProfileData? profile, PlayerRecordData? record)
    {
        // 불러오는 동안 닫았을 수 있다.
        if (!gameObject.activeSelf) return;

        Fill(profile ?? PlayerProfile.CreateDefault(PlayerAccount.Nickname), record);
        if (PlayerAccount.UserId == null) SetEditable(false, "로그인하지 않아 저장할 수 없어요");
        else if (profile == null) SetEditable(false, "프로필을 불러오지 못했어요");
        else SetEditable(true, record == null ? "전적을 불러오지 못했어요" : string.Empty);
    }

    private void Fill(PlayerProfileData profile, PlayerRecordData? record)
    {
        SelectCharacter(profile.Character);
        _nicknameInput.text = PlayerAccount.Nickname;
        _introInput.text = profile.Intro;

        _winsText.text = record?.Wins.ToString("N0") ?? EmptyRecord;
        _lossesText.text = record?.Losses.ToString("N0") ?? EmptyRecord;
        _winRateText.text = record is { } loaded ? $"{loaded.WinRate}%" : EmptyRecord;
        _gamesText.text = record?.Games.ToString("N0") ?? EmptyRecord;
        _totalScoreText.text = record?.TotalScore.ToString("N0") ?? EmptyRecord;
    }

    private void ShowNumber() =>
        _numberText.text = FriendService.MyNumber == null ? string.Empty : $"#{FriendService.MyNumber}";

    private void SetEditable(bool isEditable, string message)
    {
        _form.interactable = isEditable;
        _saveButton.interactable = isEditable;
        _messageText.text = message;
    }

    private void SelectCharacter(CharacterType character)
    {
        _character = character;
        for (int i = 0; i < _selectedFrames.Length; i++) _selectedFrames[i].SetActive(i == (int)character - 1);
        _characterText.text = RoomSlotUI.GetCharacterName(character);
        _stage.Show(StageSpot, character, false);
    }

    // Firebase 예외는 PlayerProfile이 결과 값으로 바꿔 주므로 여기서 다시 잡지 않는다.
    private async void Save()
    {
        AccountResult nicknameResult = PlayerAccount.CheckNickname(_nicknameInput.text);
        if (nicknameResult != AccountResult.Success)
        {
            _noticePopup.Open("저장 실패", PlayerAccount.GetMessage(nicknameResult));
            return;
        }
        if (BannedWords.IsIn(_introInput.text))
        {
            _noticePopup.Open("저장 실패", "소개글에 쓸 수 없는 말이\n들어 있어요");
            return;
        }

        PlayerProfileData profile = new(_nicknameInput.text, _character, _introInput.text.Trim());
        _group.interactable = false;
        _messageText.text = "저장 중...";
        bool isSaved = await PlayerProfile.SaveAsync(profile);
        if (this == null) return;

        _group.interactable = true;
        _messageText.text = string.Empty;
        if (!isSaved)
        {
            _noticePopup.Open("저장 실패", PlayerAccount.GetMessage(AccountResult.ConnectionFailed));
            return;
        }
        OnSaved?.Invoke(profile);
        Close();
    }

    private void Close()
    {
        gameObject.SetActive(false);
        OnClosed?.Invoke();
    }
}
