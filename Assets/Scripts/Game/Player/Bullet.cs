using System;
using UnityEngine;

/// <summary>
/// 앞으로 날아가다 벽이나 사람에게 맞으면 사라지는 총알. 각 PC가 따로 만든다.
/// 맞은 결과는 onEnded로 알리고, 판정은 호스트의 공격 스크립트만 한다.
/// </summary>
public class Bullet : MonoBehaviour
{
    // 한 프레임에 지나는 길에서 확인할 최대 개수. 모든 총알이 같이 쓴다.
    private static readonly RaycastHit[] _hits = new RaycastHit[16];

    private PlayerHitState _shooter;
    // 끝난 위치, 맞은 사람(없으면 null), 벽에 맞았는지
    private Action<Vector3, PlayerHitState, bool> _onEnded;
    private Vector3 _direction;
    private float _speed;
    private float _radius;
    private float _remainingDistance;

    /// <summary>만든 직후 공격 스크립트가 부른다. 판정이 필요 없는 PC는 onEnded를 비운다.</summary>
    public void Fire(PlayerHitState shooter, Vector3 direction, CharacterData character, AttackRuleData rule,
        Action<Vector3, PlayerHitState, bool> onEnded = null)
    {
        _shooter = shooter;
        _direction = direction.normalized;
        _speed = character.BulletSpeed;
        _remainingDistance = character.AttackRange;
        _radius = rule.BulletRadius;
        _onEnded = onEnded;
    }

    private void Update()
    {
        float step = Mathf.Min(_speed * Time.deltaTime, _remainingDistance);

        if (TryFindHit(step, out RaycastHit hit, out PlayerHitState player))
        {
            transform.position += _direction * hit.distance;
            End(player, player == null);
            return;
        }

        transform.position += _direction * step;
        _remainingDistance -= step;
        if (_remainingDistance <= 0f) End(null, false);
    }

    // 지나는 길에서 가장 먼저 맞는 것을 찾는다.
    private bool TryFindHit(float step, out RaycastHit nearest, out PlayerHitState player)
    {
        nearest = default;
        player = null;
        bool found = false;

        int count = Physics.SphereCastNonAlloc(transform.position, _radius, _direction, _hits, step,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hits[i];
            bool isPlayer = hit.collider.TryGetComponent(out PlayerHitState target);

            // 쏜 사람은 맞지 않는다.
            if (isPlayer && target == _shooter) continue;
            // 수풀처럼 지나갈 수 있는 영역은 통과한다.
            if (!isPlayer && hit.collider.isTrigger) continue;
            if (found && hit.distance >= nearest.distance) continue;

            found = true;
            nearest = hit;
            player = target;
        }

        return found;
    }

    private void End(PlayerHitState player, bool hitWall)
    {
        _onEnded?.Invoke(transform.position, player, hitWall);
        Destroy(gameObject);
    }
}
