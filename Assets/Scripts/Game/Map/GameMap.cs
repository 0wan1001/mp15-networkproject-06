using UnityEngine;

/// <summary>
/// 맵 하나의 시작 위치를 알려 준다. 맵 프리팹의 맨 위 오브젝트에 붙인다.
/// </summary>
public class GameMap : MonoBehaviour
{
    [Tooltip("시작 위치 4곳. 순서가 플레이어 번호 1~4와 같다")]
    [SerializeField] private Transform[] _spawnPoints;

    /// <summary>플레이어 번호(1~4)의 시작 위치. GamePlayerSpawner가 부른다.</summary>
    public Transform GetSpawnPoint(int playerNumber) => _spawnPoints[playerNumber - 1];
}
