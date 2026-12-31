using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 기본 공격과 장전. 쏘는 사람은 요청만 하고, 발사와 맞음, 총알 수는 호스트가 정한다.
/// </summary>
[RequireComponent(typeof(PlayerInputHandler), typeof(PlayerHitState), typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerCharacter), typeof(PlayerVault))]
public class PlayerAttack : NetworkBehaviour
{
    [Tooltip("모든 캐릭터가 같이 쓰는 공격 규칙")]
    [SerializeField] private AttackRuleData _attackRule;

    [Tooltip("날아가는 총알 프리팹")]
    [SerializeField] private Bullet _bulletPrefab;

    private readonly NetworkVariable<int> _ammo = new();
    private readonly NetworkVariable<bool> _isReloading = new();

    private PlayerInputHandler _inputHandler;
    private PlayerHitState _hitState;
    private PlayerMovement _movement;
    private PlayerCharacter _character;
    private PlayerVault _vault;
    // 내 화면에서 다음 총알을 쏠 수 있는 시각 (초)
    private float _nextShotTime;
    // 아래 둘은 호스트만 쓴다 (초).
    private float _nextAllowedTime;
    private float _reloadEndTime;

    /// <summary>바닥을 칠할 때 호스트에서만 알린다 (플레이어 번호, 위치, 반지름 m, 벽에 맞았는지). 페인트가 듣는다.</summary>
    public static event Action<int, Vector3, float, bool> OnPaintRequested;

    /// <summary>지금 총알 수 (발)</summary>
    public int Ammo => _ammo.Value;

    /// <summary>가득 찼을 때 총알 수 (발)</summary>
    public int MaxAmmo => _character.Data.MaxAmmo;

    /// <summary>장전 중이면 true</summary>
    public bool IsReloading => _isReloading.Value;

    /// <summary>장전에 걸리는 시간 (초)</summary>
    public float ReloadDuration => _character.Data.ReloadDuration;

    /// <summary>기본 공격 사거리 (m)</summary>
    public float AttackRange => _character.Data.AttackRange;

    private void Awake()
    {
        _inputHandler = GetComponent<PlayerInputHandler>();
        _hitState = GetComponent<PlayerHitState>();
        _movement = GetComponent<PlayerMovement>();
        _character = GetComponent<PlayerCharacter>();
        _vault = GetComponent<PlayerVault>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer) _ammo.Value = _character.Data.MaxAmmo;
        if (IsOwner) _inputHandler.OnReloadPressed += RequestReloadRpc;
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner) _inputHandler.OnReloadPressed -= RequestReloadRpc;
    }

    private void Update()
    {
        if (!IsSpawned) return;
        if (IsServer) UpdateReload();
        if (IsOwner && _inputHandler.IsAttackHeld) Shoot();
    }

    // 쏘는 사람의 PC: 답을 기다리지 않고 총알을 먼저 보여 준다.
    private void Shoot()
    {
        if (Time.time < _nextShotTime || !CanShoot()) return;
        _nextShotTime = Time.time + _character.Data.FireInterval;

        Vector3 landing = LimitRange(transform.position, _movement.AimPoint);
        // 호스트는 바로 진짜 총알을 만들므로 보여 주기용이 필요 없다.
        if (!IsServer) SpawnBullet(transform.position, landing);
        RequestFireRpc(transform.position, landing);
    }

    // 사거리보다 멀면 그 방향의 사거리 끝으로 당긴다.
    private Vector3 LimitRange(Vector3 position, Vector3 target)
    {
        Vector3 offset = target - position;
        offset.y = 0f;
        return position + Vector3.ClampMagnitude(offset, _character.Data.AttackRange);
    }

    // 카운트다운 중이거나 시간이 끝났거나 담을 넘는 중이면 쏠 수 없다. 쏘는 사람과 호스트가 둘 다 확인한다.
    private bool CanShoot() =>
        !MatchTimer.IsActionBlocked && !_hitState.IsStunned && !_vault.IsVaulting
        && !_isReloading.Value && _ammo.Value > 0;

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void RequestFireRpc(Vector3 position, Vector3 landing)
    {
        if (!CanShoot()) return;
        // 요청이 도착하는 간격은 조금씩 흔들려서, 살짝 이른 것은 받아 준다.
        if (Time.time < _nextAllowedTime - _attackRule.FireTimeTolerance) return;
        if (Vector3.Distance(position, transform.position) > _attackRule.MaxPositionError) return;

        // 일찍 받아 준 만큼 다음을 늦춰서, 평균 연사 속도는 빨라지지 않는다.
        _nextAllowedTime = Mathf.Max(Time.time, _nextAllowedTime) + _character.Data.FireInterval;
        _ammo.Value--;
        // 요청한 PC를 믿지 않고 호스트가 사거리를 다시 확인한다.
        landing = LimitRange(position, landing);
        SpawnBullet(position, landing, OnBulletEnded);
        ShowFireRpc(position, landing);
    }

    [Rpc(SendTo.NotServer)]
    private void ShowFireRpc(Vector3 position, Vector3 landing)
    {
        // 쏜 사람은 이미 보여 줬다.
        if (IsOwner) return;
        SpawnBullet(position, landing);
    }

    private void SpawnBullet(Vector3 position, Vector3 landing, Action<Vector3, PlayerHitState, bool> onEnded = null)
    {
        Vector3 start = position + Vector3.up * _attackRule.FireHeight;
        Bullet bullet = Instantiate(_bulletPrefab, start, Quaternion.identity);
        bullet.Fire(_hitState, landing, _character.Data, _attackRule, onEnded);
    }

    // 호스트의 총알이 끝났을 때만 불린다.
    private void OnBulletEnded(Vector3 position, PlayerHitState player, bool hitWall)
    {
        // 총알이 나는 동안 쏜 사람이 나갔으면 무시한다.
        if (!IsSpawned) return;

        int number = PlayerNumbers.Instance != null
            ? PlayerNumbers.Instance.GetNumber(OwnerClientId)
            : PlayerNumbers.None;

        if (player != null)
        {
            player.TakeHit(number);
            position = player.transform.position;
        }

        OnPaintRequested?.Invoke(number, position, _character.Data.PaintRadius, hitWall);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void RequestReloadRpc()
    {
        if (MatchTimer.IsActionBlocked || _hitState.IsStunned) return;
        if (_isReloading.Value || _ammo.Value == _character.Data.MaxAmmo) return;
        StartReload();
    }

    private void StartReload()
    {
        _isReloading.Value = true;
        _reloadEndTime = Time.time + _character.Data.ReloadDuration;
    }

    // 호스트만 매 프레임 부른다.
    private void UpdateReload()
    {
        // 기절하면 장전이 끊긴다. 깨어난 뒤 처음부터 다시 해야 한다.
        if (_hitState.IsStunned)
        {
            _isReloading.Value = false;
            return;
        }

        if (!_isReloading.Value)
        {
            // 총알이 없으면 알아서 장전한다. 0발로 기절했다가 깨어났을 때도 여기서 시작한다.
            if (_ammo.Value == 0) StartReload();
            return;
        }

        if (Time.time < _reloadEndTime) return;
        _ammo.Value = _character.Data.MaxAmmo;
        _isReloading.Value = false;
    }
}
