using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 내 캐릭터의 키와 마우스 입력만 받아 둔다. 이동, 공격 스크립트가 값을 읽어 간다.
/// </summary>
public class PlayerInputHandler : NetworkBehaviour
{
    [SerializeField] private InputActionReference _moveAction;

    [Tooltip("기본 공격 입력 (왼쪽 클릭)")]
    [SerializeField] private InputActionReference _attackAction;

    [Tooltip("장전 입력 (R키)")]
    [SerializeField] private InputActionReference _reloadAction;

    [Tooltip("담 넘기 입력 (스페이스)")]
    [SerializeField] private InputActionReference _vaultAction;

    /// <summary>장전 키를 누른 순간 알린다. 공격 스크립트가 듣는다.</summary>
    public event Action OnReloadPressed;

    /// <summary>담 넘기 키를 누른 순간 알린다. 담 넘기 스크립트가 듣는다.</summary>
    public event Action OnVaultPressed;

    /// <summary>WASD 입력 (-1~1). 안 누르면 0이다.</summary>
    public Vector2 MoveInput { get; private set; }

    /// <summary>공격 버튼을 누르고 있으면 true</summary>
    public bool IsAttackHeld { get; private set; }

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

    private void OnAttack(InputAction.CallbackContext context) => IsAttackHeld = context.performed;

    private void OnReload(InputAction.CallbackContext context) => OnReloadPressed?.Invoke();

    private void OnVault(InputAction.CallbackContext context) => OnVaultPressed?.Invoke();

    private void BindInputEvents()
    {
        _moveAction.action.performed += OnMove;
        _moveAction.action.canceled += OnMove;
        _moveAction.action.Enable();

        _attackAction.action.performed += OnAttack;
        _attackAction.action.canceled += OnAttack;
        _attackAction.action.Enable();

        _reloadAction.action.performed += OnReload;
        _reloadAction.action.Enable();

        _vaultAction.action.performed += OnVault;
        _vaultAction.action.Enable();
    }

    private void UnbindInputEvents()
    {
        _moveAction.action.performed -= OnMove;
        _moveAction.action.canceled -= OnMove;
        _moveAction.action.Disable();

        _attackAction.action.performed -= OnAttack;
        _attackAction.action.canceled -= OnAttack;
        _attackAction.action.Disable();

        _reloadAction.action.performed -= OnReload;
        _reloadAction.action.Disable();

        _vaultAction.action.performed -= OnVault;
        _vaultAction.action.Disable();
    }
}
