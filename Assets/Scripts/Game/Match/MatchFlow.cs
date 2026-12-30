using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 한 판의 진행. 시간을 시작하고, 0초가 되면 점수로 결과를 내거나 연장전을 시작한다. 게임 씬에 놓는다.
/// 한 사람이나 한 팀만 남으면 바로 끝낸다. 진행은 호스트만 하고, 다른 PC는 판이 시작된 것만 전적에 알린다.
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
    private PlayerNumbers _numbers;

    private void OnEnable()
    {
        _timer.OnPhaseChanged += HandlePhaseChanged;

        // 게임 씬만 따로 열었을 때는 NetworkManager가 없다.
        NetworkManager network = NetworkManager.Singleton;
        if (network == null || !network.IsServer) return;

        _sceneManager = network.SceneManager;
        _sceneManager.OnLoadEventCompleted += StartPlay;
        _timer.OnTimeUp += HandleTimeUp;
        _numbers = PlayerNumbers.Instance;
        _numbers.OnNumberReleased += HandlePlayerLeft;
    }

    private void OnDisable()
    {
        _timer.OnPhaseChanged -= HandlePhaseChanged;
        if (_sceneManager == null) return;
        _sceneManager.OnLoadEventCompleted -= StartPlay;
        _timer.OnTimeUp -= HandleTimeUp;
        _numbers.OnNumberReleased -= HandlePlayerLeft;
    }

    // 아직 카운트다운이 없어서 모두 들어오면 바로 시작한다. 카운트다운이 생기면 끝났을 때 부르게 바꾼다.
    private void StartPlay(string sceneName, LoadSceneMode mode, List<ulong> loadedClients, List<ulong> timedOutClients)
    {
        if (sceneName != SceneFlow.Game) return;
        _timer.StartPlay(RoomService.Settings.Mode == RoomMode.Team);
    }

    private void HandleTimeUp()
    {
        if (_result.TryFinish(_score.GetMatchPlayers(), _score.PaintableCellCount)) _timer.Finish();
        else _timer.StartOvertime();
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Playing) PlayerRecord.StartMatch();
    }

    // RoomSlots가 먼저 구독해서 나간 사람의 칸은 이미 비어 있다.
    private void HandlePlayerLeft(ulong clientId, int number)
    {
        // 방장이 나가거나 게임을 끌 때도 참가자가 하나씩 끊긴다. 방장의 승리로 끝내지 않는다.
        if (!_timer.IsPlaying || !RoomService.IsInRoom || NetworkManager.Singleton.ShutdownInProgress
            || Application.exitCancellationToken.IsCancellationRequested) return;

        List<MatchPlayer> players = _score.GetMatchPlayers();
        if (!MatchJudge.IsOneSideLeft(players, RoomService.Settings.Mode == RoomMode.Team)) return;

        _result.TryFinish(players, _score.PaintableCellCount);
        _timer.Finish();
    }
}
