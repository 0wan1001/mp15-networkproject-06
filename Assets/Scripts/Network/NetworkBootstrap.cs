using Unity.Netcode;
using UnityEngine;

/// <summary>
/// NetworkManager를 게임 내내 하나만 남기고, 서버가 시작되면 번호 명부(PlayerNumbers)를 만든다.
/// 접속이 끊기면 RoomService에 알린다.
/// NetworkManager 프리팹에 붙인다.
/// </summary>
[RequireComponent(typeof(NetworkManager))]
public class NetworkBootstrap : MonoBehaviour
{
    [Tooltip("플레이어 번호를 관리하는 프리팹")]
    [SerializeField] private NetworkObject _playerNumbersPrefab;

    private NetworkManager _networkManager;

    private void Awake()
    {
        _networkManager = GetComponent<NetworkManager>();

        // 타이틀로 돌아오면 씬에 놓인 NetworkManager가 또 생긴다. 먼저 있던 것만 남긴다.
        if (NetworkManager.Singleton != null && NetworkManager.Singleton != _networkManager)
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
        _networkManager.OnServerStarted += SpawnPlayerNumbers;
        _networkManager.OnClientStopped += HandleClientStopped;
    }

    private void OnDestroy()
    {
        _networkManager.OnServerStarted -= SpawnPlayerNumbers;
        _networkManager.OnClientStopped -= HandleClientStopped;
    }

    // 방장도 클라이언트를 겸하므로 방장과 참가자 모두 여기로 온다.
    private void HandleClientStopped(bool wasHost) => _ = RoomService.HandleConnectionLostAsync();

    private void SpawnPlayerNumbers()
    {
        // 씬이 바뀌어도 번호가 유지돼야 한다.
        Instantiate(_playerNumbersPrefab).Spawn(destroyWithScene: false);
    }
}
