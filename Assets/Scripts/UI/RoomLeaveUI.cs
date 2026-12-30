using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>대기실의 나가기 버튼과 확인창. 설정창의 [방 나가기]도 같은 확인창을 연다. 나가면 로비로 가고, 방장이 나가면 방이 없어진다.</summary>
public class RoomLeaveUI : MonoBehaviour
{
    [Tooltip("오른쪽 위 나가기 버튼. 누르면 확인창을 연다")]
    [SerializeField] private Button _openButton;

    [Tooltip("환경 설정 팝업. 왼쪽 아래 빨간 버튼이 [방 나가기]다")]
    [SerializeField] private SettingsPopup _settingsPopup;

    [Tooltip("확인창 전체. 뒤쪽 화면을 가리는 어두운 배경도 들어 있다")]
    [SerializeField] private GameObject _popup;

    [Tooltip("확인창의 설명 글자")]
    [SerializeField] private Text _messageText;

    [Tooltip("확인창의 나가기 버튼")]
    [SerializeField] private Button _leaveButton;

    [Tooltip("확인창을 닫는 버튼들 (취소, X)")]
    [SerializeField] private Button[] _closeButtons;

    [Tooltip("참가자에게 보여 줄 설명")]
    [TextArea]
    [SerializeField] private string _guestMessage = "로비로 돌아가요.";

    [Tooltip("방장에게 보여 줄 설명")]
    [TextArea]
    [SerializeField] private string _hostMessage = "방장이 나가면 방이 없어지고 모두 로비로 나가게 돼요.";

    private void Awake()
    {
        _openButton.onClick.AddListener(Open);
        _settingsPopup.OnExitClicked += OpenFromSettings;
        _leaveButton.onClick.AddListener(Leave);
        foreach (Button button in _closeButtons) button.onClick.AddListener(Close);
    }

    private void OnDestroy() => _settingsPopup.OnExitClicked -= OpenFromSettings;

    private void OnEnable()
    {
        RoomService.OnRoomChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => RoomService.OnRoomChanged -= Refresh;

    // 참가자는 대기실이 열린 뒤에 방 정보가 올 수 있다. 그 전에는 나갈 수 없다.
    private void Refresh() => _openButton.interactable = RoomService.IsInRoom;

    private void Open()
    {
        _messageText.text = NetworkManager.Singleton.IsHost ? _hostMessage : _guestMessage;
        _leaveButton.interactable = true;
        _popup.SetActive(true);
    }

    // 방 정보가 아직 없으면 나갈 수 없다. 설정창을 그대로 둔다.
    private void OpenFromSettings()
    {
        if (!RoomService.IsInRoom) return;

        _settingsPopup.Close();
        Open();
    }

    private void Close() => _popup.SetActive(false);

    private async void Leave()
    {
        // 나가는 동안 다시 누르지 못하게 한다. 실패해도 LeaveAsync가 로비로 보낸다.
        _leaveButton.interactable = false;
        await RoomService.LeaveAsync();

        // 방이 다른 일을 처리하는 중이면 나가지 않고 돌아온다. 다시 누를 수 있게 한다.
        if (this != null && RoomService.IsInRoom) _leaveButton.interactable = true;
    }
}
