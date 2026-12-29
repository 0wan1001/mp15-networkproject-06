using System;
using System.Collections.Generic;
using Unity.Netcode;

/// <summary>
/// 게임이 끝났을 때 호스트가 승패를 정해 모두에게 한 번 보낸다. 게임 씬에 놓는다.
/// 연장 기록은 씬과 함께 사라지므로 다음 판에서는 처음부터 다시 센다.
/// </summary>
public class MatchResult : NetworkBehaviour
{
    private bool _isOvertimeUsed;
    private bool _isFinished;

    /// <summary>결과를 받았을 때 (등수 순서의 줄, 팀전 여부). 모든 PC에서 불린다.</summary>
    public event Action<ResultRow[], bool> OnResultReceived;

    /// <summary>
    /// 남은 시간이 0이 되면 호스트가 부른다. true면 결과를 보냈으니 게임을 끝낸다.
    /// false면 1등이 동점이라 결과를 보내지 않았다. 연장전을 하고, 끝나면 다시 부른다.
    /// 연장은 한 번뿐이라 두 번째에는 항상 true다. 호스트가 아니거나 이미 끝났으면 아무것도 하지 않고 true다.
    /// </summary>
    public bool TryFinish(IReadOnlyList<MatchPlayer> players, int paintableCellCount)
    {
        if (!IsServer || _isFinished) return true;

        bool isTeam = RoomService.Settings.Mode == RoomMode.Team;
        if (!_isOvertimeUsed && MatchJudge.IsTopTied(players, isTeam))
        {
            _isOvertimeUsed = true;
            return false;
        }

        _isFinished = true;
        ShowResultRpc(MatchJudge.Judge(players, paintableCellCount, isTeam), isTeam);
        return true;
    }

    [Rpc(SendTo.Everyone)]
    private void ShowResultRpc(ResultRow[] rows, bool isTeam) => OnResultReceived?.Invoke(rows, isTeam);
}
