using Unity.Netcode;
using UnityEngine;

/// <summary>
/// PlayerInputHandler의 입력으로 내 캐릭터를 움직이고 마우스 쪽을 보게 한다.
/// 위치와 회전은 NetworkTransform(소유자 권한)이 다른 PC에 보낸다.
/// </summary>
[RequireComponent(typeof(CharacterController), typeof(PlayerInputHandler), typeof(PlayerHitState))]
[RequireComponent(typeof(PlayerCharacter), typeof(PlayerVault))]
public class PlayerMovement : NetworkBehaviour
{
    private CharacterController _controller;
    private PlayerInputHandler _inputHandler;
    private PlayerHitState _hitState;
    private PlayerCharacter _character;
    private PlayerVault _vault;
    private Camera _camera;

    /// <summary>마우스가 가리키는 바닥 위치. 내 캐릭터에서만 맞는 값이다. 공격 스크립트가 읽는다.</summary>
    public Vector3 AimPoint { get; private set; }

    private void Awake()
    {
        CacheComponents();
    }

    public override void OnNetworkSpawn()
    {
        // 남의 캐릭터는 꺼 둔다. 받은 위치로만 움직이고, 플레이어끼리 통과하게 된다.
        _controller.enabled = IsOwner;
        _camera = Camera.main;
        if (IsOwner) _camera.GetComponent<TopDownCamera>().SetTarget(transform);
    }

    private void Update()
    {
        if (!IsOwner) return;
        // 기절 중에는 이동도 회전도 하지 않는다.
        if (_hitState.IsStunned) return;
        // 카운트다운 중이거나 시간이 끝났거나 담을 넘는 중이면 멈춘다. 바로 다음에 쏘는 첫 발도 마우스 쪽으로 가게 조준만 해 둔다.
        if (MatchTimer.IsActionBlocked || _vault.IsVaulting)
        {
            UpdateAimPoint();
            return;
        }

        Move();
        LookAtMouse();
    }

    private void CacheComponents()
    {
        _controller = GetComponent<CharacterController>();
        _inputHandler = GetComponent<PlayerInputHandler>();
        _hitState = GetComponent<PlayerHitState>();
        _character = GetComponent<PlayerCharacter>();
        _vault = GetComponent<PlayerVault>();
    }

    private void Move()
    {
        Vector2 input = _inputHandler.MoveInput;
        Vector3 direction = new Vector3(input.x, 0f, input.y).normalized;
        // SimpleMove가 중력과 프레임 시간을 알아서 적용한다.
        _controller.SimpleMove(direction * _character.Data.MoveSpeed);
    }

    private void LookAtMouse()
    {
        if (!UpdateAimPoint()) return;

        Vector3 direction = AimPoint - transform.position;
        if (direction.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.LookRotation(direction);
    }

    // 마우스가 바닥을 가리키지 않으면 false다.
    private bool UpdateAimPoint()
    {
        // 캐릭터 높이에 투명한 바닥이 있다고 보고, 마우스가 가리키는 지점을 찾는다.
        Plane ground = new Plane(Vector3.up, transform.position);
        Ray ray = _camera.ScreenPointToRay(_inputHandler.MousePosition);
        if (!ground.Raycast(ray, out float distance)) return false;

        AimPoint = ray.GetPoint(distance);
        return true;
    }
}
