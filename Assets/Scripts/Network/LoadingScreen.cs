using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 모두 함께 씬을 옮길 때 화면을 가렸다가 다시 보여 준다. 언제 가리고 보일지는 호스트가 정한다.
/// PlayerNumbers 프리팹에 붙어 있어서 씬이 바뀌어도 남고, 접속이 끝나면 함께 사라진다.
/// </summary>
public class LoadingScreen : NetworkBehaviour
{
    [Tooltip("게임 로딩창을 보여 주는 최소 시간 (초, 0~5). 로딩이 빨리 끝나도 번쩍하고 지나가지 않게 한다")]
    [Range(0f, 5f)]
    [SerializeField] private float _minShowTime = 1.5f;

    private NetworkSceneManager _sceneManager;
    private bool _isMoving;
    private float _coveredTime; // 가리기 시작한 시각 (Time.unscaledTime 기준, 초)

    /// <summary>접속 중일 때만 있다. 접속 전과 나간 뒤에는 null이다.</summary>
    public static LoadingScreen Instance { get; private set; }

    public override void OnNetworkSpawn()
    {
        Instance = this;
        if (!IsServer) return;

        _sceneManager = NetworkManager.SceneManager;
        _sceneManager.OnLoadEventCompleted += HandleLoadCompleted;
    }

    public override void OnNetworkDespawn()
    {
        if (Instance == this) Instance = null;
        if (_sceneManager != null) _sceneManager.OnLoadEventCompleted -= HandleLoadCompleted;
    }

    /// <summary>모두의 화면을 가린 뒤 씬을 옮긴다. 호스트의 SceneFlow가 부른다. 이미 옮기는 중이면 무시한다.</summary>
    public void CoverAndLoad(string sceneName)
    {
        if (!_isMoving) StartCoroutine(CoverAndLoadRoutine(sceneName));
    }

    /// <summary>로딩창을 최소 시간만큼 보여 줄 때까지 기다린다. 호스트의 MatchFlow가 인원을 확인하기 전에 부른다.</summary>
    public IEnumerator WaitMinShowTimeRoutine()
    {
        while (Time.unscaledTime - _coveredTime < _minShowTime) yield return null;
    }

    /// <summary>모두의 화면을 다시 보여 주고, 다 밝아질 때까지 기다린다. 호스트의 MatchFlow가 카운트다운 전에 부른다.</summary>
    public IEnumerator RevealGameRoutine()
    {
        RevealRpc();
        yield return new WaitForSecondsRealtime(LoadingScreenUI.Instance.FadeDuration);
    }

    /// <summary>방장이 게임에서 나가기 시작하면 참가자들의 화면도 함께 가린다. RoomService가 부른다. 참가자가 부르면 아무것도 하지 않는다.</summary>
    public void NotifyHostLeaving()
    {
        if (IsServer) HostLeavingRpc();
    }

    private IEnumerator CoverAndLoadRoutine(string sceneName)
    {
        _isMoving = true;
        _coveredTime = Time.unscaledTime;
        CoverRpc(sceneName == SceneFlow.Game);
        yield return new WaitForSecondsRealtime(LoadingScreenUI.Instance.FadeDuration);

        if (SceneFlow.TryLoadNow(sceneName)) yield break;
        _isMoving = false;
        RevealRpc();
    }

    // 게임 씬은 MatchFlow가 인원을 확인한 다음에 보여 준다. 모자라면 가린 채로 대기실로 돌아간다.
    private void HandleLoadCompleted(string sceneName, LoadSceneMode mode, List<ulong> loadedClients, List<ulong> timedOutClients)
    {
        _isMoving = false;
        if (sceneName != SceneFlow.Game) RevealRpc();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void CoverRpc(bool isGame) => LoadingScreenUI.Instance.Cover(isGame);

    [Rpc(SendTo.NotServer)]
    private void HostLeavingRpc() => LoadingScreenUI.Instance.CoverUntilLobby(RoomService.LobbyMoveMessage);

    [Rpc(SendTo.ClientsAndHost)]
    private void RevealRpc() => LoadingScreenUI.Instance.Reveal();
}
