using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 한 판의 진행. 모두 들어오면 카운트다운을 하고 시간을 시작한다.
/// 0초가 되면 점수로 결과를 내거나 연장전을 시작한다. 게임 씬에 놓는다.
/// 호스트에서만 일한다.
/// </summary>
public class MatchFlow : MonoBehaviour
{
    [Tooltip("단계와 남은 시간")]
    [SerializeField] private MatchTimer _timer;

    [Tooltip("칠한 칸 점수")]
    [SerializeField] private PaintScore _score;

    [Tooltip("승패를 정해 모두에게 보내는 오브젝트")]
    [SerializeField] private MatchResult _result;

    private NetworkSceneManager _sceneManager;
    private bool _needsEnoughPlayers;

    private void OnEnable()
    {
        // 게임 씬만 따로 열었을 때는 NetworkManager가 없다.
        NetworkManager network = NetworkManager.Singleton;
        if (network == null || !network.IsServer) return;

        _sceneManager = network.SceneManager;
        _sceneManager.OnLoadEventCompleted += BeginMatch;
        _timer.OnTimeUp += HandleTimeUp;
        // 테스트용 버튼은 혼자서도 시작할 수 있어야 해서, 대기실의 시작 버튼으로 왔을 때만 인원을 확인한다.
        _needsEnoughPlayers = RoomSlots.Instance.IsStarting;
    }

    private void OnDisable()
    {
        if (_sceneManager == null) return;
        _sceneManager.OnLoadEventCompleted -= BeginMatch;
        _timer.OnTimeUp -= HandleTimeUp;
    }

    // 모두 들어왔거나 기다리는 시간(NetworkManager의 Load Scene Time Out)이 지나면 불린다.
    private void BeginMatch(string sceneName, LoadSceneMode mode, List<ulong> loadedClients, List<ulong> timedOutClients)
    {
        if (sceneName == SceneFlow.Game) StartCoroutine(BeginMatchRoutine(timedOutClients));
    }

    private IEnumerator BeginMatchRoutine(List<ulong> timedOutClients)
    {
        NetworkManager network = NetworkManager.Singleton;
        foreach (ulong clientId in timedOutClients)
        {
            // 기다리는 동안 이미 나갔을 수 있다.
            if (network.ConnectedClients.ContainsKey(clientId)) network.DisconnectClient(clientId);
        }
        // 씬 이동이 끝난 다음이어야 다시 옮길 수 있다.
        yield return null;
        // 내보낸 사람의 칸은 바로 비지 않는다. 빌 때까지 기다려야 남은 인원을 맞게 센다.
        while (RoomService.IsInRoom && HasAnyNumber(timedOutClients)) yield return null;
        if (!RoomService.IsInRoom) yield break;

        if (_needsEnoughPlayers && !RoomSlots.Instance.HasEnoughPlayers)
        {
            SceneFlow.LoadForEveryone(SceneFlow.Room);
            _ = RoomService.OpenEntryAsync();
            yield break;
        }

        _timer.StartCountdown();
        while (_timer.CountdownTime > 0f) yield return null;
        // 세는 동안 방장이 나갔을 수 있다.
        if (!RoomService.IsInRoom) yield break;
        _timer.StartPlay(RoomService.Settings.Mode == RoomMode.Team);
    }

    private static bool HasAnyNumber(List<ulong> clientIds)
    {
        // 접속이 끝나면 번호표가 먼저 사라진다.
        if (PlayerNumbers.Instance == null) return false;

        foreach (ulong clientId in clientIds)
        {
            if (PlayerNumbers.Instance.GetNumber(clientId) != PlayerNumbers.None) return true;
        }
        return false;
    }

    private void HandleTimeUp()
    {
        if (_result.TryFinish(_score.GetMatchPlayers(), _score.PaintableCellCount)) _timer.Finish();
        else _timer.StartOvertime();
    }
}
