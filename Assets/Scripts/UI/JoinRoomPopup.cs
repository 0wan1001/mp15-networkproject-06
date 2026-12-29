using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

/// <summary>방 참가 팝업. 방 코드나 방 리스트로 들어가고, 실패하면 이유를 보여 준다. LobbyUI가 연다.</summary>
public class JoinRoomPopup : MonoBehaviour
{
    // 이보다 자주 조회하면 서비스가 거절한다.
    private const float RefreshInterval = 2f; // 초

    [Tooltip("팝업 전체. 처리 중에 버튼을 한꺼번에 잠근다")]
    [SerializeField] private CanvasGroup _group;

    [Tooltip("방 코드 입력칸")]
    [SerializeField] private InputField _codeInput;

    [Tooltip("코드로 참가 버튼")]
    [SerializeField] private Button _joinButton;

    [Tooltip("닫기 버튼")]
    [SerializeField] private Button _closeButton;

    [Tooltip("실패 이유와 기다리는 중 글자")]
    [SerializeField] private Text _messageText;

    [Header("방 리스트")]
    [Tooltip("새로 고침 버튼. 누르면 2초 동안 잠긴다")]
    [SerializeField] private Button _refreshButton;
    [Tooltip("방 한 줄 프리팹")]
    [SerializeField] private RoomListRowUI _rowPrefab;
    [Tooltip("줄이 들어갈 곳")]
    [SerializeField] private RectTransform _rowParent;
    [Tooltip("열린 방이 없을 때만 켜는 글자")]
    [SerializeField] private GameObject _emptyText;

    private bool _isRefreshing;
    // 다시 조회할 수 있는 시각 (초)
    private float _nextRefreshTime;

    private void Awake()
    {
        _joinButton.onClick.AddListener(() => Join(RoomService.JoinByCodeAsync(_codeInput.text)));
        _closeButton.onClick.AddListener(() => gameObject.SetActive(false));
        _refreshButton.onClick.AddListener(() =>
        {
            _messageText.text = string.Empty;
            Refresh();
        });
    }

    private void Update()
    {
        _refreshButton.interactable = !_isRefreshing && Time.unscaledTime >= _nextRefreshTime;
    }

    /// <summary>입력칸을 비우고 팝업을 연다. 방 리스트도 한 번 불러온다.</summary>
    public void Open()
    {
        _codeInput.text = string.Empty;
        _messageText.text = string.Empty;
        gameObject.SetActive(true);
        Refresh();
    }

    // 접속 예외는 RoomService가 결과 값으로 바꿔 주므로 여기서 다시 잡지 않는다.
    private async void Join(Task<RoomResult> join)
    {
        _group.interactable = false;
        _messageText.text = "입장 중...";

        RoomResult result = await join;

        // 성공하면 방장을 따라 대기실로 넘어간다. 기다리는 동안 이미 넘어갔을 수도 있다.
        if (this == null || result == RoomResult.Success) return;
        _messageText.text = RoomService.GetMessage(result);
        _group.interactable = true;
        if (result == RoomResult.RoomGone) Refresh();
    }

    // 조회 예외는 RoomService가 null로 바꿔 주므로 여기서 다시 잡지 않는다.
    private async void Refresh()
    {
        if (_isRefreshing) return;

        _isRefreshing = true;
        // 기다리는 동안 옛 목록의 사라진 방을 누르지 못하게 비운다.
        ClearRooms();
        // 팝업을 닫았다 바로 열거나 사라진 방을 누르면 간격이 덜 지났을 수 있다.
        while (Time.unscaledTime < _nextRefreshTime)
        {
            await Task.Yield();
            if (this == null) return;
        }
        _nextRefreshTime = Time.unscaledTime + RefreshInterval;

        List<RoomInfo> rooms = await RoomService.GetRoomsAsync();

        if (this == null) return;
        _isRefreshing = false;
        if (rooms == null) _messageText.text = RoomService.GetMessage(RoomResult.ConnectionFailed);
        else ShowRooms(rooms);
    }

    private void ClearRooms()
    {
        foreach (Transform row in _rowParent) Destroy(row.gameObject);
        _emptyText.SetActive(false);
    }

    private void ShowRooms(List<RoomInfo> rooms)
    {
        foreach (RoomInfo room in rooms)
        {
            Instantiate(_rowPrefab, _rowParent).Show(room, id => Join(RoomService.JoinByIdAsync(id)));
        }
        _emptyText.SetActive(rooms.Count == 0);
    }
}
