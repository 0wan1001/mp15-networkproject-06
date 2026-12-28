using UnityEngine;
using UnityEngine.UI;

/// <summary>로비 화면. 방 만들기와 방 참가 버튼이 각 팝업을 연다.</summary>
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

    private void Awake()
    {
        _createButton.onClick.AddListener(_createPopup.Open);
        _joinButton.onClick.AddListener(_joinPopup.Open);
    }
}
