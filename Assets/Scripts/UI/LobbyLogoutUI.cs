using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>로비의 로그아웃. 설정창의 [로그아웃]을 누르면 확인 팝업을 열고, 확인하면 로그아웃하고 타이틀로 간다.</summary>
public class LobbyLogoutUI : MonoBehaviour
{
    [Tooltip("환경 설정 팝업. 왼쪽 아래 빨간 버튼이 [로그아웃]이다")]
    [SerializeField] private SettingsPopup _settingsPopup;

    [Tooltip("로그아웃 확인 팝업")]
    [SerializeField] private ConfirmPopup _confirmPopup;

    private void Awake() => _settingsPopup.OnExitClicked += Open;

    private void OnDestroy() => _settingsPopup.OnExitClicked -= Open;

    // LobbySettingsUI의 Update보다 늦게 닫는다. 먼저 닫으면 같은 ESC로 설정창이 다시 열린다.
    private void LateUpdate()
    {
        if (!_confirmPopup.gameObject.activeSelf) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) _confirmPopup.Close();
    }

    private void Open()
    {
        _settingsPopup.Close();
        _confirmPopup.Open("로그아웃", "로그아웃하고 타이틀로 돌아갈까요?", "로그아웃", LogOut);
    }

    private void LogOut()
    {
        PlayerAccount.LogOut();
        SceneFlow.LoadLocal(SceneFlow.Title);
    }
}
