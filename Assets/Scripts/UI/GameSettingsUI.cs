using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 게임 중 환경 설정과 나가기 경고창을 여닫는다. ESC 키나 오른쪽 위 버튼으로 연다.
/// 창을 연 사람만 조작이 막히고 게임은 계속된다.
/// </summary>
public class GameSettingsUI : MonoBehaviour
{
    [Tooltip("게임 단계. 플레이와 연장 중에만 창을 열 수 있다")]
    [SerializeField] private MatchTimer _timer;

    [Tooltip("오른쪽 위 톱니바퀴 버튼")]
    [SerializeField] private Button _openButton;

    [Tooltip("환경 설정 팝업")]
    [SerializeField] private SettingsPopup _settingsPopup;

    [Tooltip("나가기 경고창")]
    [SerializeField] private GameLeavePopup _leavePopup;

    [Tooltip("조준점. 마우스 화살표를 숨기므로 창이 열린 동안 끈다")]
    [SerializeField] private GameObject _crosshair;

    [Tooltip("창이 열린 동안 막을 조작 (이동, 공격, 장전). Player 프리팹의 PlayerInputHandler와 같은 것을 넣는다")]
    [SerializeField] private InputActionReference[] _blockedActions;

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
            if (!canOpen) CloseAll();
            else if (isEscapePressed) GoBack();
        }
        else if (canOpen && isEscapePressed)
        {
            _settingsPopup.Open();
        }

        bool isOpen = IsAnyOpen;
        if (isOpen == _wasOpen) return;
        _wasOpen = isOpen;
        _crosshair.SetActive(!isOpen);
        SetActionsBlocked(isOpen);
        // 마지막에 누른 버튼이 골라진 채로 남으면 엔터키로 다시 눌린다.
        EventSystem.current.SetSelectedGameObject(null);
    }

    // 끄면 누르고 있던 키도 뗀 것으로 처리되어 그 자리에 멈춘다.
    private void SetActionsBlocked(bool isBlocked)
    {
        foreach (InputActionReference reference in _blockedActions)
        {
            if (isBlocked) reference.action.Disable();
            else reference.action.Enable();
        }
    }

    private void OpenLeavePopup()
    {
        _settingsPopup.Close();
        _leavePopup.Open();
    }

    // 되돌리기 확인창이 열려 있으면 그것만 닫는다.
    private void GoBack()
    {
        if (_settingsPopup.IsOpen) _settingsPopup.GoBack();
        else _leavePopup.Close();
    }

    private void CloseAll()
    {
        _settingsPopup.Close();
        _leavePopup.Close();
    }
}
