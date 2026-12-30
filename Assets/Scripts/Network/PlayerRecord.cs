using System;
using System.Threading.Tasks;
using Firebase.Database;
using UnityEngine;

/// <summary>
/// 내 전적을 Firebase Realtime Database에 저장한다. 각자 자기 계정의 전적만 저장한다.
/// 저장 위치는 users/(계정 ID)/record다.
/// </summary>
public static class PlayerRecord
{
    private const int RetryCount = 3; // 실패했을 때 다시 시도하는 횟수
    private const int RetryDelay = 2000; // 다시 시도하기 전에 기다리는 시간 (밀리초)

    /// <summary>
    /// 한 판의 결과를 전적에 더한다. 실패하면 다시 시도하고, 끝까지 안 되면 false다. 로그인한 뒤에만 부른다.
    /// 같은 matchId로 여러 번 불러도 한 번만 더한다.
    /// </summary>
    public static async Task<bool> SaveMatchAsync(string matchId, MatchOutcome outcome, int score)
    {
        // 저장하는 동안 다른 계정으로 바뀌어도 이 판은 처음 계정의 것이다.
        string userId = PlayerAccount.UserId;

        for (int i = 0; i <= RetryCount; i++)
        {
            if (i > 0) await Task.Delay(RetryDelay);
            try
            {
                await PlayerAccount.SendAsync(() => AddMatchAsync(userId, matchId, outcome, score));
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"전적 저장 실패 ({i + 1}번째): {exception}");
            }
        }
        return false;
    }

    private static Task AddMatchAsync(string userId, string matchId, MatchOutcome outcome, int score)
    {
        DatabaseReference record = FirebaseDatabase.DefaultInstance.GetReference($"users/{userId}/record");
        return record.RunTransaction(data =>
        {
            // 답이 늦어 다시 시도했을 때, 앞의 저장이 이미 들어갔을 수 있다.
            if (data.Child("lastMatchId").Value as string == matchId) return TransactionResult.Success(data);

            Add(data.Child("games"), 1);
            Add(data.Child(GetOutcomeKey(outcome)), 1);
            Add(data.Child("totalScore"), score);
            data.Child("lastMatchId").Value = matchId;
            return TransactionResult.Success(data);
        });
    }

    // 첫 판이면 아직 값이 없다.
    private static void Add(MutableData data, int amount) => data.Value = Convert.ToInt64(data.Value ?? 0L) + amount;

    private static string GetOutcomeKey(MatchOutcome outcome) => outcome switch
    {
        MatchOutcome.Win => "wins",
        MatchOutcome.Lose => "losses",
        _ => "draws",
    };
}
