using UnityEngine;
using UnityEngine.UI;

/// <summary>방 참가 팝업. 방 코드로 들어가고, 실패하면 이유를 보여 준다. LobbyUI가 연다.</summary>
public class JoinRoomPopup : MonoBehaviour
{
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

    private void Awake()
    {
        _joinButton.onClick.AddListener(Join);
        _closeButton.onClick.AddListener(() => gameObject.SetActive(false));
    }

    /// <summary>입력칸을 비우고 팝업을 연다.</summary>
    public void Open()
    {
        _codeInput.text = string.Empty;
        _messageText.text = string.Empty;
        gameObject.SetActive(true);
    }

    // 접속 예외는 RoomService가 결과 값으로 바꿔 주므로 여기서 다시 잡지 않는다.
    private async void Join()
    {
        _group.interactable = false;
        _messageText.text = "입장 중...";

        RoomResult result = await RoomService.JoinByCodeAsync(_codeInput.text);

        // 성공하면 방장을 따라 대기실로 넘어간다. 기다리는 동안 이미 넘어갔을 수도 있다.
        if (this == null || result == RoomResult.Success) return;
        _messageText.text = RoomService.GetMessage(result);
        _group.interactable = true;
    }
}
