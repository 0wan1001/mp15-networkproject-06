using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로비 화면. 방 만들기, 방 참가, 게임 종료 버튼이 각 팝업을 연다. 연결이 끊겨 돌아왔으면 안내를 띄운다.</summary>
public class LobbyUI : MonoBehaviour
{
    [Tooltip("방 만들기 버튼")]
    [SerializeField] private Button _createButton;

    [Tooltip("방 참가 버튼")]
    [SerializeField] private Button _joinButton;

    [Tooltip("방 만들기 팝업")]
    [SerializeField] private CreateRoomPopup _createPopup;

    [Tooltip("방 참가 팝업")]
    [SerializeField] private JoinRoomPopup _joinPopup;

    [Tooltip("게임 종료 버튼 (전원 아이콘)")]
    [SerializeField] private Button _quitButton;

    [Tooltip("종료 확인 팝업")]
    [SerializeField] private QuitPopup _quitPopup;

    [Tooltip("안내 팝업")]
    [SerializeField] private NoticePopup _noticePopup;

    [Tooltip("내 프로필 칸")]
    [SerializeField] private LobbyProfileUI _profileUI;

    [Tooltip("친구 버튼")]
    [SerializeField] private Button _friendsButton;

    [Tooltip("친구 목록 팝업")]
    [SerializeField] private FriendsPopup _friendsPopup;

    private void Awake()
    {
        _createButton.onClick.AddListener(_createPopup.Open);
        _joinButton.onClick.AddListener(_joinPopup.Open);
        _quitButton.onClick.AddListener(_quitPopup.Open);
        _friendsButton.onClick.AddListener(_friendsPopup.Open);
    }

    private void Start()
    {
        _ = RoomService.PrepareAsync();
        _ = FriendService.ConnectAsync();
        switch (RoomService.TakeLostReason())
        {
            case RoomLostReason.HostLeft:
                _noticePopup.Open("방 종료 안내", "방장이 나가서 방이 없어졌어요.");
                break;
            case RoomLostReason.Disconnected:
                _noticePopup.Open("연결 끊김 안내", "방과의 연결이 끊겨 로비로 돌아왔어요.");
                break;
        }
        SettleMatch();
    }

    // 지난 게임에서 중간에 나갔으면 패배로 저장하고 알린다.
    private async void SettleMatch()
    {
        Task<bool> settling = PlayerRecord.SettleMatchAsync();
        // 방금 더한 패배까지 보이도록, 전적은 이 저장이 끝난 뒤에 읽는다.
        _profileUI.Load(settling);
        bool isLost = await settling;
        // 저장하는 동안 방에 들어갔을 수 있다.
        if (this == null || !isLost) return;
        _noticePopup.Open("연결 끊김 안내", "지난 게임이 끝나기 전에 나가졌어요.\n이 게임은 패배로 처리됐어요.");
    }
}
