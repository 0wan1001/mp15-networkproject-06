using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

/// <summary>유저 프로필 팝업. 대기실에서 닉네임을 누른 사람의 프로필과 전적을 보여 준다. 보기만 한다. RoomSlotUI가 연다.</summary>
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

    private int _openCount; // 연 횟수. 늦게 온 앞사람의 값을 버릴 때 쓴다

    private void Awake() => _closeButton.onClick.AddListener(Close);

    /// <summary>그 칸 사람의 프로필과 전적을 불러와 보여 준다.</summary>
    // Firebase 예외는 PlayerProfile과 PlayerRecord가 null로 바꿔 주므로 여기서 다시 잡지 않는다.
    public async void Open(RoomSlot slot)
    {
        int openCount = ++_openCount;
        gameObject.SetActive(true);
        _nicknameText.text = slot.Nickname.ToString();
        ShowProfile(null);
        ShowRecord(null);
        if (slot.UserId.IsEmpty)
        {
            _messageText.text = "로그인하지 않은 유저예요";
            return;
        }

        _messageText.text = "불러오는 중...";
        string userId = slot.UserId.ToString();
        Task<PlayerProfileData?> profileLoading = PlayerProfile.LoadAsync(userId);
        Task<PlayerRecordData?> recordLoading = PlayerRecord.LoadAsync(userId);
        PlayerProfileData? profile = await profileLoading;
        PlayerRecordData? record = await recordLoading;
        // 기다리는 동안 씬이 바뀌었거나 다른 사람의 프로필을 열었을 수 있다.
        if (this == null || openCount != _openCount) return;

        ShowProfile(profile);
        ShowRecord(record);
        _messageText.text = GetMessage(profile != null, record != null);
    }

    private void Close() => gameObject.SetActive(false);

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
