using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 테스트 씬에서 제한 시간을 시험하는 버튼과 글자. 방 없이 이 PC 안에서 방장과 참가자로 접속한다. 1등이 동점인지는 체크로 정한다.
/// 게임 씬에 연결하면 이 파일과 테스트 씬의 오브젝트를 지운다.
/// </summary>
public class MatchTimerTestPanel : MonoBehaviour
{
    private static readonly Rect PanelArea = new(10f, 10f, 260f, 190f); // 픽셀

    [Tooltip("테스트 씬의 NetworkManager")]
    [SerializeField] private NetworkManager _networkManager;

    [Tooltip("시험할 타이머")]
    [SerializeField] private MatchTimer _timer;

    private bool _isTied;
    private int _timeUpCount;

    private void OnEnable() => _timer.OnTimeUp += HandleTimeUp;

    private void OnDisable() => _timer.OnTimeUp -= HandleTimeUp;

    private void OnGUI()
    {
        GUILayout.BeginArea(PanelArea, GUI.skin.box);
        if (!_networkManager.IsListening) DrawConnectButtons();
        else DrawTimer();
        GUILayout.EndArea();
    }

    private void DrawConnectButtons()
    {
        if (GUILayout.Button("방장으로 시작")) _networkManager.StartHost();
        if (GUILayout.Button("참가자로 시작")) _networkManager.StartClient();
    }

    private void DrawTimer()
    {
        GUILayout.Label($"[테스트용] 단계: {_timer.Phase}");
        GUILayout.Label($"남은 시간: {_timer.RemainingTime:0.0}초");
        GUILayout.Label($"0초 알림: {_timeUpCount}번");
        if (!_timer.IsServer) return;

        _isTied = GUILayout.Toggle(_isTied, "0초에 1등 동점");
        if (GUILayout.Button("개인전 시작")) _timer.StartPlay(false);
        if (GUILayout.Button("팀전 시작")) _timer.StartPlay(true);
    }

    // 연장은 한 번뿐이라 연장이 끝나면 동점이어도 끝낸다. 게임 씬에서는 MatchResult가 정한다.
    private void HandleTimeUp()
    {
        _timeUpCount++;
        if (_isTied && _timer.Phase == GamePhase.Playing) _timer.StartOvertime();
        else _timer.Finish();
    }
}
