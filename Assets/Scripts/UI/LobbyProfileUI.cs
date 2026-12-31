using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로비의 내 프로필 칸과 로비에 서 있는 내 캐릭터. 어느 쪽이든 누르면 내 프로필 팝업을 연다.</summary>
public class LobbyProfileUI : MonoBehaviour
{
    private const int StageSpot = 1; // 무대의 자리 번호. 로비 무대에는 한 자리뿐이다

    [Header("프로필 칸")]
    [Tooltip("프로필 칸 버튼. 누르면 내 프로필 팝업이 열린다")]
    [SerializeField] private Button _button;
    [Tooltip("대표 캐릭터 얼굴")]
    [SerializeField] private Image _faceImage;
    [Tooltip("얼굴 그림. 순서가 CharacterType과 같다 (블레이즈, 닥터 스플래시, 헥스, 글리치)")]
    [SerializeField] private Sprite[] _faceSprites;
    [Tooltip("닉네임 글자")]
    [SerializeField] private Text _nicknameText;
    [Tooltip("승, 패, 승률 글자")]
    [SerializeField] private Text _recordText;

    [Header("로비 캐릭터")]
    [Tooltip("내 캐릭터를 세우는 무대")]
    [SerializeField] private RoomCharacterStage _stage;
    [Tooltip("내 캐릭터를 누르는 영역. 프로필 칸처럼 내 프로필 팝업을 연다")]
    [SerializeField] private Button _characterButton;
    [Tooltip("로비 캐릭터 머리 위 닉네임 글자")]
    [SerializeField] private Text _nameTagText;

    [Tooltip("내 프로필 팝업")]
    [SerializeField] private MyProfilePopup _popup;

    private PlayerProfileData? _profile;
    private PlayerRecordData? _record;
    private Task _loading;

    private void Awake()
    {
        _button.onClick.AddListener(OpenPopup);
        _characterButton.onClick.AddListener(OpenPopup);
        _popup.OnSaved += HandleSaved;
        _popup.OnClosed += ShowProfile;
    }

    private void OnDestroy()
    {
        _popup.OnSaved -= HandleSaved;
        _popup.OnClosed -= ShowProfile;
    }

    /// <summary>프로필과 전적을 불러와 보여 준다. LobbyUI가 로비에 들어올 때 부른다. 전적은 settling이 끝난 뒤에 읽는다.</summary>
    public void Load(Task settling)
    {
        ShowProfile();
        _loading = LoadAsync(settling);
    }

    private async Task LoadAsync(Task settling)
    {
        if (PlayerAccount.UserId == null)
        {
            // 테스트용 버튼으로 들어왔다. 임시 닉네임은 방 접속용 로그인이 끝나야 생긴다.
            await RoomService.PrepareAsync();
            _profile = PlayerProfile.CreateDefault(PlayerAccount.Nickname);
            _record = default(PlayerRecordData);
        }
        else
        {
            await settling;
            Task<PlayerProfileData?> profile = PlayerProfile.LoadMineAsync();
            Task<PlayerRecordData?> record = PlayerRecord.LoadAsync(PlayerAccount.UserId);
            // 다시 불러오다 실패해도 앞에서 읽은 값은 남긴다.
            _profile = await profile ?? _profile;
            _record = await record ?? _record;
        }

        if (this == null) return;
        // 팝업에서 캐릭터를 고르는 중이면 무대를 건드리지 않는다. 닫을 때 다시 보여 준다.
        if (!_popup.isActiveAndEnabled) ShowProfile();
    }

    private async void OpenPopup()
    {
        _popup.Open();
        await _loading;
        if (this != null && (_profile == null || _record == null))
        {
            // 앞에서 못 불러왔으면 열 때 다시 해 본다.
            if (_loading.IsCompleted) _loading = LoadAsync(Task.CompletedTask);
            await _loading;
        }
        if (this != null) _popup.Show(_profile, _record);
    }

    private void HandleSaved(PlayerProfileData profile) => _profile = profile;

    private void ShowProfile()
    {
        // 닉네임은 계정이 기준이다. 아직 못 불러왔거나 프로필 저장만 실패했어도 맞는 값이 나온다.
        PlayerProfileData profile = _profile ?? PlayerProfile.CreateDefault(PlayerAccount.Nickname);
        _faceImage.sprite = _faceSprites[(int)profile.Character - 1];
        _nicknameText.text = PlayerAccount.Nickname;
        _nameTagText.text = PlayerAccount.Nickname;
        _recordText.text = _record is { } record
            ? $"{record.Wins}승 {record.Losses}패 · 승률 {record.WinRate}%"
            : "-";
        _stage.Show(StageSpot, profile.Character, false);
    }
}
