using System;
using UnityEngine;

/// <summary>
/// 낮은 포물선으로 날아가다 바닥에 떨어지거나 벽, 사람에게 맞으면 사라지는 총알. 각 PC가 따로 만든다.
/// 맞은 결과는 onEnded로 알리고, 판정은 호스트의 공격 스크립트만 한다.
/// </summary>
public class Bullet : MonoBehaviour
{
    // 바닥에 닿기 직전에 끝나게 띄우는 틈 (m). 바닥을 벽으로 잘못 보지 않게 한다.
    private const float GroundGap = 0.05f;

    // 한 프레임에 지나는 길에서 확인할 최대 개수. 모든 총알이 같이 쓴다.
    private static readonly RaycastHit[] _hits = new RaycastHit[16];

    private PlayerHitState _shooter;
    // 끝난 위치, 맞은 사람(없으면 null), 벽에 맞았는지
    private Action<Vector3, PlayerHitState, bool> _onEnded;
    private Vector3 _start;
    private Vector3 _end;
    private float _radius;
    // 떨어질 때까지 걸리는 시간과 지난 시간 (초)
    private float _flightTime;
    private float _elapsed;
    // 높이 계산식의 값: 시작 높이 + _rise * t - _fall * t * t
    private float _rise;
    private float _fall;

    /// <summary>만든 직후 공격 스크립트가 부른다. landing은 떨어질 바닥 위치다. 판정이 필요 없는 PC는 onEnded를 비운다.</summary>
    public void Fire(PlayerHitState shooter, Vector3 landing, CharacterData character, AttackRuleData rule,
        Action<Vector3, PlayerHitState, bool> onEnded = null)
    {
        _shooter = shooter;
        _radius = rule.BulletRadius;
        _onEnded = onEnded;
        _start = transform.position;
        _end = landing + Vector3.up * (_radius + GroundGap);

        Vector3 flat = landing - _start;
        flat.y = 0f;
        _flightTime = flat.magnitude / character.BulletSpeed;

        // 가장 높은 곳이 딱 PeakHeight가 되는 포물선을 구한다.
        float up = Mathf.Sqrt(rule.PeakHeight - rule.FireHeight);
        float down = Mathf.Sqrt(rule.PeakHeight - _radius - GroundGap);
        _rise = 2f * up * (up + down);
        _fall = (up + down) * (up + down);
    }

    private void Update()
    {
        _elapsed += Time.deltaTime;
        float t = _elapsed < _flightTime ? _elapsed / _flightTime : 1f;
        Vector3 move = GetPosition(t) - transform.position;

        if (TryFindHit(move, out RaycastHit hit, out PlayerHitState player))
        {
            transform.position += move.normalized * hit.distance;
            End(player, player == null);
            return;
        }

        transform.position += move;
        if (t >= 1f) End(null, false);
    }

    // t는 0(발사)~1(떨어짐)
    private Vector3 GetPosition(float t)
    {
        Vector3 position = Vector3.Lerp(_start, _end, t);
        position.y = _start.y + _rise * t - _fall * t * t;
        return position;
    }

    // 지나는 길에서 가장 먼저 맞는 것을 찾는다.
    private bool TryFindHit(Vector3 move, out RaycastHit nearest, out PlayerHitState player)
    {
        nearest = default;
        player = null;
        bool found = false;

        int count = Physics.SphereCastNonAlloc(transform.position, _radius, move.normalized, _hits, move.magnitude,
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
