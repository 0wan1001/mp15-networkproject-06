using System;
using System.Threading.Tasks;
using Firebase.Database;
using UnityEngine;

/// <summary>전적 한 명분. 한 판도 안 했으면 모두 0이다.</summary>
public readonly struct PlayerRecordData
{
    public PlayerRecordData(int games, int wins, int losses, long totalScore)
    {
        Games = games;
        Wins = wins;
        Losses = losses;
        TotalScore = totalScore;
    }

    /// <summary>판 수. 무승부도 들어 있어서 승과 패의 합보다 클 수 있다.</summary>
    public int Games { get; }

    /// <summary>승</summary>
    public int Wins { get; }

    /// <summary>패</summary>
    public int Losses { get; }

    /// <summary>누적 스코어</summary>
    public long TotalScore { get; }

    /// <summary>승률 (%, 0~100). 소수점은 반올림한다. 한 판도 안 했으면 0이다.</summary>
    public int WinRate => Games == 0 ? 0 : (int)Math.Round(100.0 * Wins / Games, MidpointRounding.AwayFromZero);
}

/// <summary>
/// 내 전적을 Firebase Realtime Database에 저장한다. 각자 자기 계정의 전적만 저장한다.
/// 저장 위치는 users/(계정 ID)/record다. 로그인하지 않은 사람은 아무것도 저장하지 않는다.
/// 판을 시작할 때 "게임 중" 표시(playingMatchId)를 남기고, 판이 끝나면 지운다. 남아 있으면 중간에 나간 판이다.
/// </summary>
public static class PlayerRecord
{
    private const int RetryCount = 3; // 실패했을 때 다시 시도하는 횟수
    private const int RetryDelay = 2000; // 다시 시도하기 전에 기다리는 시간 (밀리초)
    private const string PlayingKey = "playingMatchId";
    private const string LastKey = "lastMatchId";

    private static string _matchId; // 지금 하는 판이나 마지막으로 한 판의 번호
    private static bool _isPlaying;
    private static Task<bool> _lastSave = Task.FromResult(true); // 표시를 지우는 마지막 저장

    /// <summary>판이 시작됐다고 알린다. "게임 중" 표시를 저장한다. 플레이가 시작될 때 MatchFlow가 부른다.</summary>
    public static void StartMatch()
    {
        if (PlayerAccount.UserId == null) return;

        _matchId = Guid.NewGuid().ToString();
        _isPlaying = true;
        _ = MarkPlayingAsync(_matchId);
    }

    /// <summary>
    /// 지금 판의 결과를 전적에 더한다. 실패하면 다시 시도하고, 끝까지 안 되면 false다. 결과를 받은 ResultUI가 부른다.
    /// 같은 판은 여러 번 불러도 한 번만 더한다.
    /// </summary>
    public static Task<bool> SaveMatchAsync(MatchOutcome outcome, int score)
    {
        string matchId = _matchId;
        _isPlaying = false;
        return _lastSave = UpdateAsync(record => AddMatch(record, matchId, outcome, score), RetryCount);
    }

    /// <summary>
    /// 게임 중에 직접 나가는 판을 패배로 더한다. 게임 중이 아니면 아무것도 하지 않는다. RoomService.LeaveMatchAsync가 부른다.
    /// 나가는 사람을 오래 붙잡지 않도록 한 번만 시도한다. 실패하면 표시가 남아 로비에서 패배로 바뀐다.
    /// </summary>
    public static async Task LoseMatchAsync()
    {
        if (!_isPlaying) return;

        string matchId = _matchId;
        _isPlaying = false;
        await (_lastSave = UpdateAsync(record => AddMatch(record, matchId, MatchOutcome.Lose, 0), 0));
    }

    /// <summary>
    /// 연결이 끊긴 판을 기록하지 않고 표시만 지운다. RoomService가 참가자에게만 부른다. 한 번만 시도한다.
    /// 방장이 끊긴 것이면 내 인터넷은 되므로 지워지고, 내가 끊긴 것이면 실패해서 표시가 남는다.
    /// </summary>
    public static void CancelMatch()
    {
        if (!_isPlaying) return;

        string matchId = _matchId;
        _isPlaying = false;
        _lastSave = UpdateAsync(record =>
        {
            if (record.Child(PlayingKey).Value as string == matchId) record.Child(PlayingKey).Value = null;
        }, 0);
    }

    /// <summary>끝난 판을 저장하는 중이면 끝날 때까지 기다린다. 예외는 나지 않는다. PlayerAccount가 로그아웃하기 전에 부른다.</summary>
    public static Task WaitForSaveAsync() => _lastSave;

    /// <summary>"게임 중" 표시가 남아 있으면 그 판을 패배로 더한다. 더했으면 true다. LobbyUI가 로비에 들어올 때 부른다.</summary>
    public static async Task<bool> SettleMatchAsync()
    {
        string lastMatchId = _matchId;
        // 방금 끝난 판을 아직 저장하는 중이면 표시가 남아 있다. 다 끝난 뒤에 본다.
        await _lastSave;

        bool isLost = false;
        bool isSaved = await UpdateAsync(record =>
        {
            // 기다리는 사이에 새 판을 시작했으면 그 판의 표시일 수 있다. 남은 표시는 StartMatch가 처리한다.
            // 서버 값을 받으면 처음부터 다시 불리므로 isLost도 다시 정한다.
            isLost = _matchId == lastMatchId && LoseMarkedMatch(record);
        }, 0);
        return isSaved && isLost;
    }

    /// <summary>계정의 전적을 읽는다. 실패하면 null이다. 예외는 나지 않는다. 프로필 화면이 부른다.</summary>
    public static async Task<PlayerRecordData?> LoadAsync(string userId)
    {
        try
        {
            DataSnapshot record = null;
            await PlayerAccount.SendAsync(async () => record = await GetReference(userId).GetValueAsync());
            return new PlayerRecordData(
                (int)ReadNumber(record, "games"),
                (int)ReadNumber(record, GetOutcomeKey(MatchOutcome.Win)),
                (int)ReadNumber(record, GetOutcomeKey(MatchOutcome.Lose)),
                ReadNumber(record, "totalScore"));
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"전적 읽기 실패: {exception}");
            return null;
        }
    }

    private static async Task MarkPlayingAsync(string matchId)
    {
        // 앞 판을 아직 저장하는 중이면 그 표시를 중간에 나간 것으로 잘못 본다.
        await _lastSave;
        await UpdateAsync(record =>
        {
            // 다시 시도하는 사이에 판이 끝났으면 표시를 남기지 않는다.
            if (!_isPlaying || _matchId != matchId || record.Child(PlayingKey).Value as string == matchId) return;

            // 로비에서 인터넷이 안 돼 처리하지 못한 판이 남아 있을 수 있다. 덮어쓰면 패배가 사라진다.
            LoseMarkedMatch(record);
            record.Child(PlayingKey).Value = matchId;
        }, RetryCount);
    }

    // 표시가 남은 판을 패배로 더한다. 표시가 없으면 false다.
    private static bool LoseMarkedMatch(MutableData record)
    {
        if (record.Child(PlayingKey).Value is not string matchId) return false;

        AddMatch(record, matchId, MatchOutcome.Lose, 0);
        return true;
    }

    // 전적을 읽고 바꾸는 일을 한 번에 한다. 로그인하지 않았거나 끝까지 실패하면 false다. 예외는 나지 않는다.
    private static async Task<bool> UpdateAsync(Action<MutableData> change, int retryCount)
    {
        // 저장하는 동안 다른 계정으로 바뀌어도 이 판은 처음 계정의 것이다.
        string userId = PlayerAccount.UserId;
        if (userId == null) return false;

        for (int i = 0; i <= retryCount; i++)
        {
            if (i > 0) await Task.Delay(RetryDelay);
            try
            {
                await PlayerAccount.SendAsync(() => RunTransactionAsync(userId, change));
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"전적 저장 실패 ({i + 1}번째): {exception}");
            }
        }
        return false;
    }

    private static Task RunTransactionAsync(string userId, Action<MutableData> change)
    {
        return GetReference(userId).RunTransaction(data =>
        {
            change(data);
            return TransactionResult.Success(data);
        });
    }

    private static void AddMatch(MutableData record, string matchId, MatchOutcome outcome, int score)
    {
        if (record.Child(PlayingKey).Value as string == matchId) record.Child(PlayingKey).Value = null;
        // 답이 늦어 다시 시도했을 때, 앞의 저장이 이미 들어갔을 수 있다.
        if (record.Child(LastKey).Value as string == matchId) return;

        Add(record.Child("games"), 1);
        Add(record.Child(GetOutcomeKey(outcome)), 1);
        Add(record.Child("totalScore"), score);
        record.Child(LastKey).Value = matchId;
    }

    private static DatabaseReference GetReference(string userId) =>
        FirebaseDatabase.DefaultInstance.GetReference($"users/{userId}/record");

    // 아직 0인 항목은 값이 없다.
    private static long ReadNumber(DataSnapshot record, string key) => Convert.ToInt64(record.Child(key).Value ?? 0L);

    // 첫 판이면 아직 값이 없다.
    private static void Add(MutableData data, int amount) => data.Value = Convert.ToInt64(data.Value ?? 0L) + amount;

    private static string GetOutcomeKey(MatchOutcome outcome) => outcome switch
    {
        MatchOutcome.Win => "wins",
        MatchOutcome.Lose => "losses",
        _ => "draws",
    };
}
