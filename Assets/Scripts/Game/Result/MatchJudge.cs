using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>칸 수로 순위와 승패를 정한다. 호스트의 MatchResult가 부른다.</summary>
public static class MatchJudge
{
    /// <summary>1등이 둘 이상이면 true. 퍼센트가 아니라 칸 수로 비교한다. 팀전은 팀 합계로 본다.</summary>
    public static bool IsTopTied(IReadOnlyList<MatchPlayer> players, bool isTeam)
    {
        Dictionary<int, int> cellCounts = SumCells(players, isTeam);
        return IsTopTied(cellCounts);
    }

    /// <summary>한 사람이나 한 팀만 남았으면 true.</summary>
    public static bool IsOneSideLeft(IReadOnlyList<MatchPlayer> players, bool isTeam) => SumCells(players, isTeam).Count <= 1;

    /// <summary>결과창에 보여 줄 줄을 등수 순서로 만든다.</summary>
    public static ResultRow[] Judge(IReadOnlyList<MatchPlayer> players, int paintableCellCount, bool isTeam)
    {
        Dictionary<int, int> cellCounts = SumCells(players, isTeam);
        bool isTopTied = IsTopTied(cellCounts);

        return players.Where(player => !player.HasLeft).Select(player =>
        {
            int side = GetSide(player, isTeam);
            int rank = 1 + cellCounts.Values.Count(count => count > cellCounts[side]);
            int teamScore = players.Where(other => GetSide(other, isTeam) == side).Sum(other => other.Score);

            return new ResultRow
            {
                Number = player.Number,
                Team = player.Team,
                Rank = rank,
                Outcome = GetOutcome(rank, isTopTied),
                Percent = ToPercent(player.CellCount, paintableCellCount),
                TeamPercent = ToPercent(cellCounts[side], paintableCellCount),
                Score = player.Score,
                TeamScore = teamScore,
                Contribution = ToPercent(player.Score, teamScore),
                Nickname = player.Nickname,
                Color = player.Color,
            };
        }).OrderBy(row => row.Rank).ThenBy(row => isTeam ? row.Team : row.Number).ThenBy(row => row.Number).ToArray();
    }

    // 개인전은 한 사람이 한 편이다.
    private static int GetSide(MatchPlayer player, bool isTeam) => isTeam ? player.Team : player.Number;

    private static Dictionary<int, int> SumCells(IReadOnlyList<MatchPlayer> players, bool isTeam) =>
        players.GroupBy(player => GetSide(player, isTeam))
            .ToDictionary(side => side.Key, side => side.Sum(player => player.CellCount));

    private static bool IsTopTied(Dictionary<int, int> cellCounts)
    {
        int best = cellCounts.Values.Max();
        return cellCounts.Values.Count(count => count == best) > 1;
    }

    private static MatchOutcome GetOutcome(int rank, bool isTopTied)
    {
        if (rank > 1) return MatchOutcome.Lose;
        return isTopTied ? MatchOutcome.Draw : MatchOutcome.Win;
    }

    // 아무도 칠하지 않으면 팀 스코어가 0이다.
    private static int ToPercent(int part, int total) => total == 0 ? 0 : Mathf.RoundToInt(100f * part / total);
}
