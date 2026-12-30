using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>한 사람의 승패. 네트워크로 보내므로 값을 바꾸지 않는다.</summary>
public enum MatchOutcome : byte
{
    Win = 0,
    Lose = 1,
    Draw = 2,
}

/// <summary>판정에 넣는 한 사람의 기록. 게임이 끝날 때 호스트가 채워서 MatchResult.TryFinish에 넘긴다.</summary>
public struct MatchPlayer
{
    /// <summary>플레이어 번호 (1~4)</summary>
    public int Number;

    /// <summary>팀 번호. 같은 팀끼리 같은 값이면 된다. 개인전에서는 쓰지 않는다.</summary>
    public int Team;

    public string Nickname;

    /// <summary>페인트 색. 팀전이면 팀 색</summary>
    public Color32 Color;

    /// <summary>끝났을 때 이 사람의 칸 수 (칸)</summary>
    public int CellCount;

    /// <summary>새로 내 것으로 만든 칸의 누적 수 (칸)</summary>
    public int Score;

    /// <summary>중간에 나간 팀원이면 true. 팀 합계에만 더하고 결과창 줄은 만들지 않는다.</summary>
    public bool HasLeft;
}

/// <summary>결과창 한 줄. 호스트가 계산해서 보내고, 각 PC는 다시 계산하지 않고 그대로 보여 준다.</summary>
public struct ResultRow : INetworkSerializable
{
    public int Number;
    public int Team;

    /// <summary>등수 (1부터). 동점이면 같은 등수이고 다음 등수는 건너뛴다. 팀전이면 팀의 등수다.</summary>
    public int Rank;

    public MatchOutcome Outcome;

    /// <summary>본인이 칠한 비율 (%)</summary>
    public int Percent;

    /// <summary>팀이 칠한 비율 (%). 개인전이면 본인 값과 같다.</summary>
    public int TeamPercent;

    public int Score;

    /// <summary>팀 스코어 합. 개인전이면 본인 값과 같다.</summary>
    public int TeamScore;

    /// <summary>팀 스코어 중 본인 몫 (%)</summary>
    public int Contribution;

    public FixedString64Bytes Nickname;
    public Color32 Color;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Number);
        serializer.SerializeValue(ref Team);
        serializer.SerializeValue(ref Rank);
        serializer.SerializeValue(ref Outcome);
        serializer.SerializeValue(ref Percent);
        serializer.SerializeValue(ref TeamPercent);
        serializer.SerializeValue(ref Score);
        serializer.SerializeValue(ref TeamScore);
        serializer.SerializeValue(ref Contribution);
        serializer.SerializeValue(ref Nickname);
        serializer.SerializeValue(ref Color);
    }
}
