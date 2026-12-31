using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

/// <summary>유저 프로필 팝업. 고른 사람의 프로필과 전적을 보여 준다. 친구 요청, 친구 삭제, 차단도 한다. RoomSlotUI, FriendsPopup, LobbyPlazaUI가 연다.</summary>
public class UserProfilePopup : MonoBehaviour
{
    private const string EmptyRecord = "-";

    [Header("프로필")]
    [Tooltip("대표 캐릭터 얼굴. 불러오기 전에는 끈다")]
    [SerializeField] private Image _faceImage;
    [Tooltip("얼굴 그림. 순서가 CharacterType과 같다 (블레이즈, 닥터 스플래시, 헥스, 글리치)")]
    [SerializeField] private Sprite[] _faceSprites;
    [Tooltip("닉네임 글자")]
    [SerializeField] private Text _nicknameText;
    [Tooltip("닉네임 뒤 #숫자 글자")]
    [SerializeField] private Text _numberText;
    [Tooltip("한 줄 소개 글자")]
    [SerializeField] private Text _introText;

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
    [Tooltip("불러오는 중이거나 보여 줄 수 없는 이유")]
    [SerializeField] private Text _messageText;
    [Tooltip("닫기 버튼 (X)")]
    [SerializeField] private Button _closeButton;
    [Tooltip("친구 요청과 친구 삭제 버튼. 내 프로필이거나 로그인하지 않은 사람이면 끈다")]
    [SerializeField] private Button _friendButton;
    [Tooltip("친구 요청과 친구 삭제 버튼 글자")]
    [SerializeField] private Text _friendButtonText;
    [Tooltip("차단과 차단 해제 버튼. 끄는 때는 위와 같다")]
    [SerializeField] private Button _blockButton;
    [Tooltip("차단과 차단 해제 버튼 글자")]
    [SerializeField] private Text _blockButtonText;
    [Tooltip("귓속말 버튼. 로비 채팅창이 없으면 끈다")]
    [SerializeField] private Button _whisperButton;
    [Tooltip("귓속말을 쓸 로비 채팅창. 로비 씬에서만 넣고, 대기실에서는 비워 둔다")]
    [SerializeField] private LobbyChatUI _lobbyChat;
    [Tooltip("삭제와 차단을 한 번 더 묻는 팝업. 씬에 있는 것을 넣는다")]
    [SerializeField] private ConfirmPopup _confirmPopup;

    private int _openCount; // 연 횟수. 늦게 온 앞사람의 값을 버릴 때 쓴다
    private string _userId;
    private string _nickname;
    private string _number; // #숫자. 아직 못 불러왔으면 null
    private bool _isRunning; // 불러오는 중이거나 친구 요청, 삭제, 차단의 답을 기다리는 중

    private void Awake()
    {
        _closeButton.onClick.AddListener(Close);
        _friendButton.onClick.AddListener(ChangeFriend);
        _blockButton.onClick.AddListener(ChangeBlock);
        _whisperButton.onClick.AddListener(StartWhisper);
    }

    private void OnEnable() => FriendService.OnChanged += ShowButtons;

    private void OnDisable() => FriendService.OnChanged -= ShowButtons;

    /// <summary>대기실 칸의 사람을 보여 준다.</summary>
    public void Open(RoomSlot slot) => Open(slot.UserId.ToString(), slot.Nickname.ToString());

    /// <summary>그 사람의 프로필과 전적을 불러와 보여 준다. 로그인하지 않은 사람이면 userId가 빈 글자다.</summary>
    // Firebase 예외는 PlayerProfile과 PlayerRecord가 null로 바꿔 주므로 여기서 다시 잡지 않는다.
    public async void Open(string userId, string nickname)
    {
        int openCount = ++_openCount;
        _userId = userId;
        _nickname = nickname;
        _number = null;
        // 다 불러오기 전에 누르면 결과 글자가 불러오기 결과에 덮인다.
        _isRunning = userId.Length > 0;
        gameObject.SetActive(true);
        _nicknameText.text = nickname;
        _numberText.text = string.Empty;
        ShowButtons();
        ShowProfile(null);
        ShowRecord(null);
        if (userId.Length == 0)
        {
            _messageText.text = "로그인하지 않은 유저예요";
            return;
        }

        _messageText.text = "불러오는 중...";
        Task<PlayerProfileData?> profileLoading = PlayerProfile.LoadAsync(userId);
        Task<PlayerRecordData?> recordLoading = PlayerRecord.LoadAsync(userId);
        Task<string> numberLoading = FriendService.LoadNumberAsync(userId);
        PlayerProfileData? profile = await profileLoading;
        PlayerRecordData? record = await recordLoading;
        string number = await numberLoading;
        // 기다리는 동안 씬이 바뀌었거나 다른 사람의 프로필을 열었을 수 있다.
        if (this == null || openCount != _openCount) return;

        _isRunning = false;
        _number = number;
        ShowButtons();
        ShowProfile(profile);
        ShowRecord(record);
        _numberText.text = number == null ? string.Empty : $"#{number}";
        _messageText.text = GetMessage(profile != null, record != null);
    }

    /// <summary>삭제하기 전에 묻는 말</summary>
    public static string GetRemoveQuestion(string nickname) => $"{nickname}님을 친구에서 삭제할까요?";

    /// <summary>차단하기 전에 묻는 말</summary>
    public static string GetBlockQuestion(string nickname) =>
        $"{nickname}님을 차단할까요?\n친구에서 삭제되고, 채팅과 친구 요청이\n나에게 보이지 않아요.";

    /// <summary>팝업을 닫는다.</summary>
    public void Close() => gameObject.SetActive(false);

    private void ShowButtons()
    {
        bool canUse = FriendService.IsConnected && _userId.Length > 0 && _userId != PlayerAccount.UserId;
        bool isBlocked = FriendService.IsBlocked(_userId);
        _friendButton.gameObject.SetActive(canUse && !isBlocked);
        _blockButton.gameObject.SetActive(canUse);
        _whisperButton.gameObject.SetActive(canUse && !isBlocked && _lobbyChat != null);
        _friendButton.interactable = !_isRunning;
        _blockButton.interactable = !_isRunning;
        _whisperButton.interactable = !_isRunning && _number != null;
        _friendButtonText.text = FriendService.IsFriend(_userId) ? "친구 삭제" : "친구 요청";
        _blockButtonText.text = isBlocked ? "차단 해제" : "차단";
    }

    private void StartWhisper()
    {
        Close();
        _lobbyChat.StartWhisper($"{_nickname}#{_number}");
    }

    private void ChangeFriend()
    {
        string userId = _userId;
        if (!FriendService.IsFriend(userId))
        {
            Run(RequestAsync(userId));
            return;
        }
        _confirmPopup.Open("친구 삭제", GetRemoveQuestion(_nickname), "삭제",
            () => Run(GetMessageAsync(FriendService.RemoveAsync(userId), "친구를 삭제했어요")));
    }

    private void ChangeBlock()
    {
        string userId = _userId;
        if (FriendService.IsBlocked(userId))
        {
            Run(GetMessageAsync(FriendService.UnblockAsync(userId), "차단을 풀었어요"));
            return;
        }
        _confirmPopup.Open("유저 차단", GetBlockQuestion(_nickname), "차단",
            () => Run(GetMessageAsync(FriendService.BlockAsync(userId), "차단했어요")));
    }

    // 끝날 때까지 버튼을 잠그고, 끝나면 결과를 보여 준다.
    private async void Run(Task<string> request)
    {
        int openCount = _openCount;
        _isRunning = true;
        ShowButtons();
        _messageText.text = "처리 중...";
        string message = await request;
        if (this == null || openCount != _openCount) return;

        _isRunning = false;
        ShowButtons();
        _messageText.text = message;
    }

    private static async Task<string> RequestAsync(string userId) =>
        FriendService.GetMessage(await FriendService.RequestAsync(userId));

    private static async Task<string> GetMessageAsync(Task<bool> request, string doneMessage) =>
        await request ? doneMessage : FriendService.GetMessage(FriendResult.Failed);

    private void ShowProfile(PlayerProfileData? profile)
    {
        _faceImage.enabled = profile != null;
        if (profile is { } loaded) _faceImage.sprite = _faceSprites[(int)loaded.Character - 1];
        _introText.text = profile?.Intro ?? string.Empty;
    }

    private void ShowRecord(PlayerRecordData? record)
    {
        _winsText.text = record?.Wins.ToString("N0") ?? EmptyRecord;
        _lossesText.text = record?.Losses.ToString("N0") ?? EmptyRecord;
        _winRateText.text = record is { } loaded ? $"{loaded.WinRate}%" : EmptyRecord;
        _gamesText.text = record?.Games.ToString("N0") ?? EmptyRecord;
        _totalScoreText.text = record?.TotalScore.ToString("N0") ?? EmptyRecord;
    }

    private static string GetMessage(bool hasProfile, bool hasRecord)
    {
        if (hasProfile && hasRecord) return string.Empty;
        if (hasProfile) return "전적을 불러오지 못했어요";
        return hasRecord ? "프로필을 불러오지 못했어요" : "프로필과 전적을 불러오지 못했어요";
    }
}
