using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 수풀에 들어간 적을 내 화면에서 숨긴다. 각 PC가 자기 화면에서 처리하고, 맞는 판정에는 영향이 없다.
/// </summary>
[RequireComponent(typeof(PlayerHitState), typeof(PlayerAttack))]
public class PlayerBushHide : NetworkBehaviour
{
    [Tooltip("보이는 시간과 가장자리 여유를 담은 규칙 데이터")]
    [SerializeField] private BushRuleData _bushRule;

    [Tooltip("같이 숨길 머리 위 이름 캔버스")]
    [SerializeField] private Canvas _nameTag;

    private readonly Collider[] _hits = new Collider[16];
    private PlayerHitState _hitState;
    private PlayerAttack _attack;
    private Renderer[] _renderers;
    private bool _isEnemy;
    private bool _isHidden;
    private int _lastAmmo;
    private int _lastGauge;
    // 이 시각까지는 수풀 안에서도 보인다 (초).
    private float _revealEndTime;

    private void Awake()
    {
        _hitState = GetComponent<PlayerHitState>();
        _attack = GetComponent<PlayerAttack>();
    }

    public override void OnNetworkSpawn() => _isEnemy = !IsOwner && !IsMyTeam();

    private void Update()
    {
        if (!IsSpawned || !_isEnemy) return;

        // 총알이 줄었으면 쏜 것이고, 게이지가 늘었으면 맞은 것이다. 그래서 따로 보내는 값이 없다.
        if (_attack.Ammo < _lastAmmo || _hitState.Gauge > _lastGauge)
        {
            _revealEndTime = Time.time + _bushRule.RevealDuration;
        }
        _lastAmmo = _attack.Ammo;
        _lastGauge = _hitState.Gauge;

        SetHidden(Time.time >= _revealEndTime && IsInBush());
    }

    // 테스트 씬에는 대기실 정보가 없다. 그때는 모두 적으로 본다.
    private bool IsMyTeam() =>
        RoomSlots.Instance != null && _hitState.IsTeammate(PlayerNumbers.Instance.LocalNumber);

    // 맵에서 트리거인 상자는 수풀 영역(BushZone)뿐이다.
    private bool IsInBush()
    {
        int count = Physics.OverlapSphereNonAlloc(
            transform.position, _bushRule.EdgeMargin, _hits, Physics.AllLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            if (_hits[i].isTrigger && _hits[i] is BoxCollider) return true;
        }
        return false;
    }

    private void SetHidden(bool isHidden)
    {
        if (_isHidden == isHidden) return;
        _isHidden = isHidden;
        // 모델은 네트워크에 생길 때 끼워지므로, 처음 숨길 때 찾는다.
        if (_renderers == null) _renderers = GetComponentsInChildren<Renderer>(true);
        // enabled는 무적 깜빡임(PlayerBlink)이 쓰고 있어서 다른 스위치로 숨긴다.
        foreach (Renderer part in _renderers) part.forceRenderingOff = isHidden;
        _nameTag.enabled = !isHidden;
    }
}
