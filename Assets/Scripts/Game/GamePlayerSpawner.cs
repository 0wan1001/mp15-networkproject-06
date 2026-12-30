using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 모두 게임 씬에 들어오면 호스트가 한 사람당 캐릭터 하나를 만든다. 게임 씬에 놓는다.
/// 개인전은 네 귀퉁이에 랜덤으로, 팀전은 팀마다 서로 반대쪽 끝에 세운다.
/// 대기실로 돌아가면 캐릭터는 씬과 함께 사라진다.
/// </summary>
public class GamePlayerSpawner : MonoBehaviour
{
    [Tooltip("플레이어 캐릭터 프리팹")]
    [SerializeField] private NetworkObject _playerPrefab;

    [Tooltip("고른 맵을 띄우는 곳. 시작 위치를 여기서 받는다")]
    [SerializeField] private MapLoader _mapLoader;

    private NetworkSceneManager _sceneManager;

    private void OnEnable()
    {
        // 게임 씬만 따로 열었을 때는 NetworkManager가 없다.
        NetworkManager network = NetworkManager.Singleton;
        if (network == null || !network.IsServer) return;

        _sceneManager = network.SceneManager;
        _sceneManager.OnLoadEventCompleted += SpawnPlayers;
    }

    private void OnDisable()
    {
        if (_sceneManager == null) return;
        _sceneManager.OnLoadEventCompleted -= SpawnPlayers;
    }

    private void SpawnPlayers(string sceneName, LoadSceneMode mode, List<ulong> loadedClients, List<ulong> timedOutClients)
    {
        if (sceneName != SceneFlow.Game) return;

        List<int> freeSpots = CreateShuffledSpots();
        foreach (ulong clientId in loadedClients)
        {
            // 로딩 중에 나간 사람은 번호가 없다.
            int number = PlayerNumbers.Instance.GetNumber(clientId);
            if (number == PlayerNumbers.None) continue;

            Transform point = _mapLoader.Current.GetSpawnPoint(TakeSpot(freeSpots, number));
            NetworkObject player = Instantiate(_playerPrefab, point.position, point.rotation);
            player.SpawnAsPlayerObject(clientId, destroyWithScene: true);
        }
    }

    // 자리 번호를 섞은 목록
    private static List<int> CreateShuffledSpots()
    {
        var spots = new List<int>();
        for (int spot = 1; spot <= GameMap.SpawnPointCount; spot++) spots.Insert(Random.Range(0, spots.Count + 1), spot);
        return spots;
    }

    // 빈자리 하나를 꺼낸다. 팀전이면 자기 팀 쪽 끝에서 꺼낸다.
    private static int TakeSpot(List<int> freeSpots, int number)
    {
        int index = 0;
        if (RoomService.Settings.Mode == RoomMode.Team && RoomSlots.Instance.TryGetSlot(number, out RoomSlot slot))
        {
            // 테스트용 버튼으로 시작하면 한 팀이 자리보다 많을 수 있다. 그때는 남은 자리에 선다.
            index = Mathf.Max(0, freeSpots.FindIndex(spot => GameMap.GetTeamOfSpawnPoint(spot) == slot.Team));
        }

        int taken = freeSpots[index];
        freeSpots.RemoveAt(index);
        return taken;
    }
}
