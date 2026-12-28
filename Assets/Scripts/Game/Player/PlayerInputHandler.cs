using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 내 캐릭터의 키와 마우스 입력만 받아 둔다. 이동, 공격 스크립트가 값을 읽어 간다.
/// </summary>
public class PlayerInputHandler : NetworkBehaviour
{
    [SerializeField] private InputActionReference _moveAction;

    /// <summary>WASD 입력 (-1~1). 안 누르면 0이다.</summary>
    public Vector2 MoveInput { get; private set; }

    /// <summary>화면에서 마우스가 있는 위치 (픽셀)</summary>
    public Vector2 MousePosition => Mouse.current.position.ReadValue();

    public override void OnNetworkSpawn()
    {
        // 남의 캐릭터가 내 키에 반응하지 않게 한다.
        if (!IsOwner) return;
        BindInputEvents();
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner) return;
        UnbindInputEvents();
    }

    private void OnMove(InputAction.CallbackContext context) => MoveInput = context.ReadValue<Vector2>();

    private void BindInputEvents()
    {
        _moveAction.action.performed += OnMove;
        _moveAction.action.canceled += OnMove;
        _moveAction.action.Enable();
    }

    private void UnbindInputEvents()
    {
        _moveAction.action.performed -= OnMove;
        _moveAction.action.canceled -= OnMove;
        _moveAction.action.Disable();
    }
}
