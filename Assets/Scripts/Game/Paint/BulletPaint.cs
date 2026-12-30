using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 총알(Bullet)이 끝난 자리에 페인트를 터뜨린다. 칠할 곳은 호스트가 정하고, 그 정보를 받은 모든 PC가 똑같이 그린다.
/// 페인트를 쓰는 씬에 하나만 둔다.
/// </summary>
public class BulletPaint : NetworkBehaviour
{
    private const float ProbeDistance = 0.6f; // m. 총알이 멈춘 자리에서 벽이나 바닥을 찾는 거리. 총알 반지름보다 길어야 한다
    private const int WallDirections = 16; // 개. 둘레에서 벽을 찾아보는 방향

    // 한 번에 확인할 최대 개수
    private readonly RaycastHit[] _hits = new RaycastHit[16];

    [Tooltip("페인트를 관리하는 오브젝트")]
    [SerializeField] private PaintManager _manager;

    private void OnEnable() => PlayerAttack.OnPaintRequested += Paint;

    private void OnDisable() => PlayerAttack.OnPaintRequested -= Paint;

    // position은 총알 가운데이거나, 맞은 사람의 발밑이다. radius는 칠할 반지름(m)이다.
    // PlayerAttack이 호스트에서만 부른다.
    private void Paint(int playerNumber, Vector3 position, float radius, bool hitWall)
    {
        // 번호를 아직 못 받은 사람은 칠하지 않는다.
        if (playerNumber == PlayerNumbers.None) return;
        if (!TryFindSurface(position, hitWall, out RaycastHit surface)) return;

        PaintSettings settings = _manager.Settings;
        // 보통 속도로 맞은 것으로 터뜨려야 칠하는 반지름이 캐릭터 능력치와 같다.
        Vector3 velocity = GetDirection(playerNumber, position, surface.normal) * settings.Splash.ReferenceSpeed;
        SplatRpc(surface.point, surface.normal, velocity, radius / settings.Splash.Radius, (byte)playerNumber,
            Random.Range(1, int.MaxValue), PaintManager.IsPaintable(surface.collider));
    }

    // 색은 보내지 않고 각 PC가 번호로 찾는다. 순서가 바뀌면 덧칠한 색이 달라지므로, 순서가 지켜지는 기본 방식(Reliable)으로 보낸다.
    [Rpc(SendTo.Everyone)]
    private void SplatRpc(Vector3 position, Vector3 normal, Vector3 velocity, float size, byte playerNumber, int seed, bool isPaintable) =>
        _manager.Splat(new PaintHit(position, normal, velocity, size, _manager.GetPlayerColor(playerNumber), playerNumber, seed, isPaintable));

    // 벽에 맞았으면 둘레에서 먼저 찾는다. 바닥이 더 가까워도 벽을 칠해야 벽에 쏜 총알이 점수가 되지 않는다.
    private bool TryFindSurface(Vector3 position, bool hitWall, out RaycastHit nearest)
    {
        nearest = default;
        bool isFound = false;
        for (int i = 0; hitWall && i < WallDirections; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, 360f * i / WallDirections, 0f) * Vector3.forward;
            float distance = isFound ? nearest.distance : ProbeDistance;
            if (!TryFindNearest(position, direction, distance, out RaycastHit hit)) continue;
            nearest = hit;
            isFound = true;
        }
        if (isFound) return true;

        // 발밑 위치는 바닥 높이라서 조금 위에서 내려다본다. 벽에 맞은 총알은 이미 떠 있다.
        Vector3 start = hitWall ? position : position + Vector3.up * (ProbeDistance * 0.5f);
        return TryFindNearest(start, Vector3.down, ProbeDistance, out nearest);
    }

    private bool TryFindNearest(Vector3 start, Vector3 direction, float distance, out RaycastHit nearest)
    {
        nearest = default;
        bool isFound = false;
        int count = Physics.RaycastNonAlloc(start, direction, _hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hits[i];
            // 옆에 선 사람에게는 칠하지 않는다.
            if (hit.collider is CharacterController || isFound && hit.distance >= nearest.distance) continue;
            nearest = hit;
            isFound = true;
        }
        return isFound;
    }

    // 쏜 사람에게서 멀어지는 쪽으로 튄다. 바닥에는 비스듬히(45도) 떨어진 것으로 본다.
    private static Vector3 GetDirection(int playerNumber, Vector3 position, Vector3 normal)
    {
        if (!PlayerNumbers.Instance.TryGetClientId(playerNumber, out ulong clientId)
            || !NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client)
            || client.PlayerObject == null) return -normal;

        Vector3 away = position - client.PlayerObject.transform.position;
        away.y = 0f;
        // 바로 앞에서 터졌거나 벽 반대쪽이면 곧게 부딪힌 것으로 본다.
        if (away.sqrMagnitude < 0.01f || Vector3.Dot(away, normal) > 0.01f) return -normal;
        return normal.y > 0.5f ? (away.normalized - normal).normalized : away.normalized;
    }
}
