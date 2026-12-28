using UnityEngine;
using UnityEngine.UI;

/// <summary>대기실에 방 코드를 보여 주고, 버튼을 누르면 복사한다.</summary>
public class RoomCodeUI : MonoBehaviour
{
    [Tooltip("방 코드 글자")]
    [SerializeField] private Text _codeText;

    [Tooltip("복사 버튼")]
    [SerializeField] private Button _copyButton;

    private void Awake() => _copyButton.onClick.AddListener(Copy);

    private void OnEnable()
    {
        RoomService.OnRoomChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => RoomService.OnRoomChanged -= Refresh;

    private void Refresh()
    {
        // 참가자는 대기실이 열린 뒤에 방 정보가 올 수 있다. 오면 OnRoomChanged로 다시 불린다.
        _codeText.text = RoomService.IsInRoom ? RoomService.Code : string.Empty;
        _copyButton.interactable = RoomService.IsInRoom;
    }

    private void Copy() => GUIUtility.systemCopyBuffer = RoomService.Code;
}
