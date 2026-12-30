using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 게임 중 환경 설정과 나가기 경고창을 여닫는다. ESC 키나 오른쪽 위 버튼으로 연다.
/// 창을 열어도 게임은 계속되고 조작도 막지 않는다.
/// </summary>
public class GameSettingsUI : MonoBehaviour
{
    [Tooltip("게임 단계. 플레이와 연장 중에만 창을 열 수 있다")]
    [SerializeField] private MatchTimer _timer;

    [Tooltip("오른쪽 위 ESC 버튼")]
    [SerializeField] private Button _openButton;

    [Tooltip("환경 설정 팝업")]
    [SerializeField] private SettingsPopup _settingsPopup;

    [Tooltip("나가기 경고창")]
    [SerializeField] private GameLeavePopup _leavePopup;

    [Tooltip("조준점. 마우스 화살표를 숨기므로 창이 열린 동안 끈다")]
    [SerializeField] private GameObject _crosshair;

    private bool _wasOpen;

    private bool IsAnyOpen => _settingsPopup.IsOpen || _leavePopup.IsOpen;

    private void Awake()
    {
        _openButton.onClick.AddListener(_settingsPopup.Open);
        _settingsPopup.OnExitClicked += OpenLeavePopup;
    }

    private void OnDestroy() => _settingsPopup.OnExitClicked -= OpenLeavePopup;

    private void Update()
    {
        // 게임이 끝나거나 나가기 시작하면 열린 창도 닫는다.
        bool canOpen = _timer.IsSpawned && _timer.IsPlaying && RoomService.IsInRoom && !RoomService.IsBusy;
        _openButton.gameObject.SetActive(canOpen);

        Keyboard keyboard = Keyboard.current;
        bool isEscapePressed = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
        if (IsAnyOpen)
        {
            if (!canOpen || isEscapePressed) CloseAll();
        }
        else if (canOpen && isEscapePressed)
        {
            _settingsPopup.Open();
        }

        bool isOpen = IsAnyOpen;
        // 마지막에 누른 버튼이 골라진 채로 남으면 엔터키로 다시 눌린다.
        if (isOpen != _wasOpen) EventSystem.current.SetSelectedGameObject(null);
        _wasOpen = isOpen;
        _crosshair.SetActive(!isOpen);
    }

    private void OpenLeavePopup()
    {
        _settingsPopup.Close();
        _leavePopup.Open();
    }

    private void CloseAll()
    {
        _settingsPopup.Close();
        _leavePopup.Close();
    }
}
