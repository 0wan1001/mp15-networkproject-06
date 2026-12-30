using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>게임 중 나가기 경고창. 나가면 패배로 저장하고 로비로 간다. GameSettingsUI가 연다.</summary>
public class GameLeavePopup : MonoBehaviour
{
    [Tooltip("경고창의 설명 글자. 방장과 참가자가 다르다")]
    [SerializeField] private Text _messageText;

    [Tooltip("나가기 버튼")]
    [SerializeField] private Button _leaveButton;

    [Tooltip("경고창을 닫는 버튼들 (계속하기, X)")]
    [SerializeField] private Button[] _closeButtons;

    [Tooltip("참가자에게 보여 줄 설명")]
    [TextArea]
    [SerializeField] private string _guestMessage = "이 게임에 다시 들어올 수 없어요.";

    [Tooltip("방장에게 보여 줄 설명")]
    [TextArea]
    [SerializeField] private string _hostMessage =
        "방장이 나가면 게임이 끝나고 모두 나가게 돼요.\n다른 플레이어의 이번 게임은 기록되지 않아요.";

    /// <summary>경고창이 열려 있으면 true</summary>
    public bool IsOpen => gameObject.activeSelf;

    private void Awake()
    {
        // 나가는 동안 다시 눌러도 LeaveMatchAsync가 한 번만 처리한다.
        _leaveButton.onClick.AddListener(() => _ = RoomService.LeaveMatchAsync());
        foreach (Button button in _closeButtons) button.onClick.AddListener(Close);
    }

    /// <summary>경고창을 연다.</summary>
    public void Open()
    {
        _messageText.text = NetworkManager.Singleton.IsHost ? _hostMessage : _guestMessage;
        gameObject.SetActive(true);
    }

    /// <summary>경고창을 닫는다.</summary>
    public void Close() => gameObject.SetActive(false);
}
