using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 한 판의 진행. 시간을 시작하고, 0초가 되면 점수로 결과를 내거나 연장전을 시작한다. 게임 씬에 놓는다.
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

    private void OnEnable()
    {
        // 게임 씬만 따로 열었을 때는 NetworkManager가 없다.
        NetworkManager network = NetworkManager.Singleton;
        if (network == null || !network.IsServer) return;

        _sceneManager = network.SceneManager;
        _sceneManager.OnLoadEventCompleted += StartPlay;
        _timer.OnTimeUp += HandleTimeUp;
    }

    private void OnDisable()
    {
        if (_sceneManager == null) return;
        _sceneManager.OnLoadEventCompleted -= StartPlay;
        _timer.OnTimeUp -= HandleTimeUp;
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
}
