/// <summary>게임 한 판의 단계. MatchTimer가 바꾼다. 네트워크로 보내므로 값을 바꾸지 않는다.</summary>
public enum GamePhase : byte
{
    /// <summary>시작 전. 게임 씬이 열리면 이 단계다.</summary>
    Countdown = 0,
    Playing = 1,
    Overtime = 2,
    Finished = 3,
}
