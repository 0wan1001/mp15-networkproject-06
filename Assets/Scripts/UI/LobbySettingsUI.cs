using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>로비와 대기실의 환경 설정. ESC 키나 오른쪽 위 톱니바퀴 버튼으로 여닫는다.</summary>
public class LobbySettingsUI : MonoBehaviour
{
    [Tooltip("톱니바퀴 버튼")]
    [SerializeField] private Button _openButton;

    [Tooltip("환경 설정 팝업")]
    [SerializeField] private SettingsPopup _settingsPopup;

    [Tooltip("같은 화면의 다른 팝업. 하나라도 열려 있으면 ESC로 설정을 여닫지 않는다")]
    [SerializeField] private GameObject[] _otherPopups;

    private void Awake() => _openButton.onClick.AddListener(Open);

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
        // 설정창이 열린 뒤에 안내 팝업이 위에 뜰 수도 있다.
        if (IsOtherPopupOpen()) return;
        // 채팅을 쓰다가 누른 ESC는 입력만 끝낸다.
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected != null && selected.TryGetComponent(out InputField _))
        {
            EventSystem.current.SetSelectedGameObject(null);
            return;
        }

        if (_settingsPopup.IsOpen) _settingsPopup.GoBack();
        else if (!RoomService.IsBusy) Open();
    }

    private void Open()
    {
        _settingsPopup.Open();
        // 톱니바퀴 버튼이 골라진 채로 남으면 엔터키로 다시 눌린다.
        EventSystem.current.SetSelectedGameObject(null);
    }

    private bool IsOtherPopupOpen()
    {
        foreach (GameObject popup in _otherPopups)
        {
            if (popup.activeSelf) return true;
        }
        return false;
    }
}
