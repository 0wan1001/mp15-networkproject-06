using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Firebase.Database;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>친구 요청의 결과. 화면에 보여 줄 문구는 FriendService.GetMessage로 얻는다.</summary>
public enum FriendResult
{
    Requested,
    Accepted,
    InvalidTag,
    NotFound,
    Self,
    AlreadyFriend,
    Blocked,
    Failed,
}

/// <summary>
/// 친구, 받은 요청, 차단 목록과 닉네임 뒤 #숫자. Firebase Realtime Database에 저장한다.
/// 로비에 들어올 때 연결하고, 그 뒤로는 방과 게임에서도 목록을 계속 받는다. 사람은 모두 계정 ID로 구분한다.
/// </summary>
public static class FriendService
{
    private const string FriendsPath = "friends"; // friends/(내 ID)/(친구 ID). 두 사람 쪽에 모두 적는다
    private const string RequestsPath = "friendRequests"; // friendRequests/(받는 사람 ID)/(보낸 사람 ID)
    private const string BlocksPath = "blocks"; // blocks/(내 ID)/(차단한 사람 ID)
    private const string BlockedByPath = "blockedBy"; // blockedBy/(내 ID)/(나를 차단한 사람 ID). blocks와 늘 같이 바꾼다
    private const string NumbersPath = "userNumbers"; // userNumbers/(계정 ID) = 숫자
    private const string NumberOwnersPath = "numberOwners"; // numberOwners/(숫자) = 계정 ID
    private const string TagPattern = "^(.+)#([0-9]{4})$";
    private const int NumberCount = 10000; // 개. 0000~9999
    private const int NumberAttempts = 10; // 번. 고른 숫자를 이미 누가 쓰면 다시 고른다

    private static readonly UserIdList FriendList = new(FriendsPath);
    private static readonly UserIdList RequestList = new(RequestsPath);
    private static readonly UserIdList BlockList = new(BlocksPath);
    private static readonly UserIdList BlockedByList = new(BlockedByPath);

    private static Task _connecting;
    private static bool _isLoadingNumber;
    private static int _loginId; // 로그아웃할 때마다 1씩 커진다. 늦게 끝난 요청이 앞 계정의 것인지 이것으로 안다

    /// <summary>네 목록을 모두 받았으면 true</summary>
    public static bool IsConnected { get; private set; }

    /// <summary>내 #숫자 네 자리. 아직 못 받았으면 null이다.</summary>
    public static string MyNumber { get; private set; }

    /// <summary>내 친구의 계정 ID. 먼저 친구가 된 사람부터다.</summary>
    public static IReadOnlyList<string> Friends => FriendList.UserIds;

    /// <summary>나에게 친구 요청을 보낸 사람의 계정 ID. 차단한 사람은 빠져 있다.</summary>
    public static IEnumerable<string> Requests => RequestList.UserIds.Where(userId => !IsBlocked(userId));

    /// <summary>내가 차단한 사람의 계정 ID</summary>
    public static IReadOnlyList<string> Blocks => BlockList.UserIds;

    /// <summary>목록, 연결 상태, 내 숫자가 바뀌었을 때</summary>
    public static event Action OnChanged;

    /// <summary>친구이면 true</summary>
    public static bool IsFriend(string userId) => FriendList.UserIds.Contains(userId);

    /// <summary>내가 차단한 사람이면 true. 채팅이 글을 숨길 때 부른다.</summary>
    public static bool IsBlocked(string userId) => BlockList.UserIds.Contains(userId);

    /// <summary>나를 차단한 사람이면 true</summary>
    public static bool IsBlockedBy(string userId) => BlockedByList.UserIds.Contains(userId);

    /// <summary>둘 중 한 명이라도 차단했으면 true. 서로 보이지 않아야 하는 로비 채팅과 광장에서 쓴다.</summary>
    public static bool IsHiddenInLobby(string userId) => IsBlocked(userId) || IsBlockedBy(userId);

    /// <summary>
    /// 목록을 받기 시작하고 처음 값이 올 때까지 기다린다. 이미 연결했으면 바로 끝난다. 예외는 나지 않는다.
    /// 로그인하지 않았으면 아무것도 하지 않는다.
    /// </summary>
    public static Task ConnectAsync()
    {
        if (PlayerAccount.UserId == null) return Task.CompletedTask;

        bool isRunning = _connecting != null && !_connecting.IsCompleted;
        if (!isRunning && (!IsConnected || MyNumber == null)) _connecting = TryConnectAsync();
        return _connecting;
    }

    /// <summary>목록과 내 숫자를 비우고 받기를 멈춘다. 로그아웃할 때 PlayerAccount가 부른다.</summary>
    public static void Clear()
    {
        _loginId++;
        StopListening();
        FriendList.Clear();
        RequestList.Clear();
        BlockList.Clear();
        BlockedByList.Clear();
        MyNumber = null;
        _connecting = null;
        _isLoadingNumber = false;
    }

    /// <summary>닉네임#숫자로 찾아서 친구 요청을 보낸다. 예외는 나지 않는다.</summary>
    public static async Task<FriendResult> RequestByTagAsync(string tag)
    {
        (FriendResult? error, string userId) = await FindByTagAsync(tag);
        return error ?? await RequestAsync(userId);
    }

    /// <summary>닉네임#숫자로 계정 ID를 찾는다. 찾았으면 Error가 null이다. 예외는 나지 않는다.</summary>
    public static async Task<(FriendResult? Error, string UserId)> FindByTagAsync(string tag)
    {
        Match match = Regex.Match(tag.Trim(), TagPattern);
        if (!match.Success) return (FriendResult.InvalidTag, null);

        string userId = null;
        try
        {
            await PlayerAccount.SendAsync(async () =>
                userId = (await GetReference(NumberOwnersPath, match.Groups[2].Value).GetValueAsync()).Value as string);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"유저 찾기 실패: {exception}");
            return (FriendResult.Failed, null);
        }
        if (userId == null) return (FriendResult.NotFound, null);

        PlayerProfileData? profile = await PlayerProfile.LoadAsync(userId);
        if (profile is not { } found) return (FriendResult.Failed, null);
        return found.Nickname == match.Groups[1].Value.Trim() ? (null, userId) : (FriendResult.NotFound, null);
    }

    /// <summary>친구 요청을 보낸다. 상대가 먼저 보낸 요청이 있으면 바로 친구가 된다. 예외는 나지 않는다.</summary>
    public static async Task<FriendResult> RequestAsync(string userId)
    {
        if (userId == PlayerAccount.UserId) return FriendResult.Self;
        if (IsFriend(userId)) return FriendResult.AlreadyFriend;
        if (IsBlocked(userId)) return FriendResult.Blocked;
        if (RequestList.UserIds.Contains(userId)) return await AcceptAsync(userId) ? FriendResult.Accepted : FriendResult.Failed;

        bool isSent = await TryUpdateAsync(new Dictionary<string, object>
        {
            [$"{RequestsPath}/{userId}/{PlayerAccount.UserId}"] = ServerValue.Timestamp,
        });
        return isSent ? FriendResult.Requested : FriendResult.Failed;
    }

    /// <summary>받은 요청을 수락한다. 실패하면 false다.</summary>
    public static Task<bool> AcceptAsync(string userId)
    {
        Dictionary<string, object> values = CreateRequestRemoval(userId);
        values[$"{FriendsPath}/{PlayerAccount.UserId}/{userId}"] = ServerValue.Timestamp;
        values[$"{FriendsPath}/{userId}/{PlayerAccount.UserId}"] = ServerValue.Timestamp;
        return TryUpdateAsync(values);
    }

    /// <summary>받은 요청을 거절한다. 상대에게 알리지 않는다. 실패하면 false다.</summary>
    public static Task<bool> RejectAsync(string userId) => TryUpdateAsync(new Dictionary<string, object>
    {
        [$"{RequestsPath}/{PlayerAccount.UserId}/{userId}"] = null,
    });

    /// <summary>친구를 삭제한다. 상대의 목록에서도 내가 빠진다. 실패하면 false다.</summary>
    public static Task<bool> RemoveAsync(string userId) => TryUpdateAsync(CreateFriendRemoval(userId));

    /// <summary>차단한다. 친구와 주고받은 요청도 지운다. 실패하면 false다.</summary>
    public static Task<bool> BlockAsync(string userId)
    {
        Dictionary<string, object> values = CreateRequestRemoval(userId);
        foreach ((string path, object value) in CreateFriendRemoval(userId)) values[path] = value;
        values[$"{BlocksPath}/{PlayerAccount.UserId}/{userId}"] = ServerValue.Timestamp;
        values[$"{BlockedByPath}/{userId}/{PlayerAccount.UserId}"] = ServerValue.Timestamp;
        return TryUpdateAsync(values);
    }

    /// <summary>차단을 푼다. 친구로 돌아오지는 않는다. 실패하면 false다.</summary>
    public static Task<bool> UnblockAsync(string userId) => TryUpdateAsync(new Dictionary<string, object>
    {
        [$"{BlocksPath}/{PlayerAccount.UserId}/{userId}"] = null,
        [$"{BlockedByPath}/{userId}/{PlayerAccount.UserId}"] = null,
        // 차단한 동안 온 요청은 숨겨 두기만 했다. 풀자마자 나타나지 않게 지운다.
        [$"{RequestsPath}/{PlayerAccount.UserId}/{userId}"] = null,
    });

    /// <summary>그 사람의 #숫자를 읽는다. 아직 없거나 실패하면 null이다. 예외는 나지 않는다.</summary>
    public static async Task<string> LoadNumberAsync(string userId)
    {
        try
        {
            string number = null;
            await PlayerAccount.SendAsync(async () => number = await ReadNumberAsync(userId));
            return number;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"#숫자 읽기 실패: {exception}");
            return null;
        }
    }

    /// <summary>요청 결과를 화면에 보여 줄 문구로 바꾼다.</summary>
    public static string GetMessage(FriendResult result) => result switch
    {
        FriendResult.Requested => "친구 요청을 보냈어요",
        FriendResult.Accepted => "친구가 됐어요",
        FriendResult.InvalidTag => "닉네임#숫자 네 자리로 입력하세요",
        FriendResult.NotFound => "그런 유저가 없어요",
        FriendResult.Self => "나에게는 보낼 수 없어요",
        FriendResult.AlreadyFriend => "이미 친구예요",
        FriendResult.Blocked => "차단한 유저예요. 먼저 차단을 풀어 주세요",
        _ => "서버에 연결하지 못했어요",
    };

    private static async Task TryConnectAsync()
    {
        int loginId = _loginId;
        try
        {
            if (!IsConnected)
            {
                await PlayerAccount.SendAsync(() => loginId != _loginId
                    ? Task.CompletedTask
                    : Task.WhenAll(FriendList.Listen(), RequestList.Listen(), BlockList.Listen(), BlockedByList.Listen()));
                if (loginId != _loginId) return;
                IsConnected = true;
                OnChanged?.Invoke();
            }
            // 채팅이 목록을 기다리므로 숫자까지 기다리게 하지 않는다.
            if (MyNumber == null) LoadMyNumber();
        }
        catch (Exception exception)
        {
            // 로그아웃하면 기다리던 값이 오지 않아 여기로 온다. 다음 계정이 받는 목록을 멈추면 안 된다.
            if (loginId != _loginId) return;

            Debug.LogWarning($"친구 목록 연결 실패: {exception}");
            StopListening();
            OnChanged?.Invoke();
        }
    }

    private static async void LoadMyNumber()
    {
        if (_isLoadingNumber) return;

        _isLoadingNumber = true;
        int loginId = _loginId;
        string userId = PlayerAccount.UserId;
        try
        {
            string number = null;
            await PlayerAccount.SendAsync(async () => number = await LoadOrCreateNumberAsync(userId));
            if (loginId != _loginId) return;

            MyNumber = number;
            OnChanged?.Invoke();
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"#숫자 만들기 실패: {exception}");
        }
        if (loginId == _loginId) _isLoadingNumber = false;
    }

    private static void StopListening()
    {
        IsConnected = false;
        FriendList.Stop();
        RequestList.Stop();
        BlockList.Stop();
        BlockedByList.Stop();
    }

    private static async Task<string> LoadOrCreateNumberAsync(string userId)
    {
        string number = await ReadNumberAsync(userId);
        for (int i = 0; number == null && i < NumberAttempts; i++)
        {
            string candidate = Random.Range(0, NumberCount).ToString("D4");
            if ((await GetReference(NumberOwnersPath, candidate).GetValueAsync()).Exists) continue;

            // 두 곳을 한 번에 적는다. 그사이 다른 사람이 가져갔으면 규칙이 막아서 예외가 나고, 다음에 다시 만든다.
            await FirebaseDatabase.DefaultInstance.RootReference.UpdateChildrenAsync(new Dictionary<string, object>
            {
                [$"{NumberOwnersPath}/{candidate}"] = userId,
                [$"{NumbersPath}/{userId}"] = candidate,
            });
            number = candidate;
        }
        return number;
    }

    private static async Task<string> ReadNumberAsync(string userId) =>
        (await GetReference(NumbersPath, userId).GetValueAsync()).Value as string;

    // 여러 곳을 한 번에 바꾼다. 하나라도 막히면 아무것도 바뀌지 않는다. 값이 null이면 지운다.
    private static async Task<bool> TryUpdateAsync(Dictionary<string, object> values)
    {
        try
        {
            await PlayerAccount.SendAsync(() => FirebaseDatabase.DefaultInstance.RootReference.UpdateChildrenAsync(values));
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"친구 목록 바꾸기 실패: {exception}");
            return false;
        }
    }

    private static Dictionary<string, object> CreateFriendRemoval(string userId) => new()
    {
        [$"{FriendsPath}/{PlayerAccount.UserId}/{userId}"] = null,
        [$"{FriendsPath}/{userId}/{PlayerAccount.UserId}"] = null,
    };

    // 서로 요청을 보냈을 수 있어서 양쪽을 모두 지운다.
    private static Dictionary<string, object> CreateRequestRemoval(string userId) => new()
    {
        [$"{RequestsPath}/{PlayerAccount.UserId}/{userId}"] = null,
        [$"{RequestsPath}/{userId}/{PlayerAccount.UserId}"] = null,
    };

    private static DatabaseReference GetReference(string path, string key) =>
        FirebaseDatabase.DefaultInstance.GetReference($"{path}/{key}");

    /// <summary>(경로)/(내 ID) 아래에 있는 계정 ID 목록. 바뀔 때마다 다시 받는다.</summary>
    private class UserIdList
    {
        private readonly string _path;
        private DatabaseReference _reference;
        private TaskCompletionSource<bool> _firstValue;

        public UserIdList(string path) => _path = path;

        public List<string> UserIds { get; private set; } = new();

        /// <summary>받기 시작한다. 처음 값이 오면 끝나고, 규칙이 막으면 예외가 난다.</summary>
        public Task Listen()
        {
            Stop();
            _firstValue = new TaskCompletionSource<bool>();
            _reference = GetReference(_path, PlayerAccount.UserId);
            _reference.ValueChanged += HandleValueChanged;
            return _firstValue.Task;
        }

        /// <summary>받기를 멈춘다. 이미 받은 목록은 남긴다. 연결이 끊겨도 차단한 사람의 글은 계속 숨기기 위해서다.</summary>
        public void Stop()
        {
            if (_reference == null) return;
            _reference.ValueChanged -= HandleValueChanged;
            _reference = null;
        }

        /// <summary>이미 받은 목록도 비운다.</summary>
        public void Clear() => UserIds = new List<string>();

        private void HandleValueChanged(object sender, ValueChangedEventArgs args)
        {
            if (args.DatabaseError != null)
            {
                // 처음 값을 기다리는 중이면 TryConnectAsync가 정리한다.
                if (_firstValue.TrySetException(args.DatabaseError.ToException())) return;
                StopListening();
                OnChanged?.Invoke();
                return;
            }

            UserIds = args.Snapshot.Children
                .OrderBy(child => Convert.ToInt64(child.Value))
                .Select(child => child.Key)
                .ToList();
            _firstValue.TrySetResult(true);
            OnChanged?.Invoke();
        }
    }
}
