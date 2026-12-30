using UnityEngine;

/// <summary>
/// 맵 하나의 시작 위치를 알려 준다. 맵 프리팹의 맨 위 오브젝트에 붙인다.
/// </summary>
public class GameMap : MonoBehaviour
{
    /// <summary>맵마다 있는 시작 위치 수 (곳)</summary>
    public const int SpawnPointCount = 4;

    [Tooltip("시작 위치 4곳. 1·2번은 한쪽 끝(1팀), 3·4번은 반대쪽 끝(2팀)이어야 한다")]
    [SerializeField] private Transform[] _spawnPoints;

    /// <summary>자리 번호(1~4)의 시작 위치. GamePlayerSpawner가 부른다.</summary>
    public Transform GetSpawnPoint(int spot) => _spawnPoints[spot - 1];

    /// <summary>그 자리를 팀전에서 쓰는 팀 (1~2)</summary>
    public static int GetTeamOfSpawnPoint(int spot) => spot <= SpawnPointCount / 2 ? 1 : 2;
}
