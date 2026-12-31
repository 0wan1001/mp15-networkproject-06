using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Database;
using UnityEngine;

/// <summary>받은 귓속말 한 줄</summary>
public readonly struct Whisper
{
    public Whisper(string nickname, string number, string text)
    {
        Nickname = nickname;
        Number = number;
        Text = text;
    }

    /// <summary>보낸 사람의 닉네임</summary>
    public string Nickname { get; }

    /// <summary>보낸 사람의 #숫자 네 자리</summary>
    public string Number { get; }

    /// <summary>내용. 금지어를 가리기 전이다.</summary>
    public string Text { get; }
}

/// <summary>
/// 로비에 있는 두 사람의 귓속말. Firebase Realtime Database로 주고받고, 받은 사람이 바로 지운다.
/// 로비에 있는 동안만 lobbyUsers에 나를 적어 두어서, 보내는 사람이 내가 로비에 있는지 알 수 있다. LobbyChat이 만든다.
/// </summary>
public class WhisperService
{
    private const string WhispersPath = "whispers"; // whispers/(받는 사람 ID)/(글 ID)
    private const string LobbyUsersPath = "lobbyUsers"; // lobbyUsers/(계정 ID) = 로비에 들어온 시각
    private const string ConnectionPath = ".info/connected"; // Firebase가 정해 둔 자리. 서버와 연결돼 있으면 true
    private const string UserIdKey = "userId";
    private const string NicknameKey = "nickname";
    private const string NumberKey = "number";
    private const string TextKey = "text";
    private const string TimeKey = "time";

    // 이미 받은 글의 ID. 지우기 전에 다시 연결되면 Firebase가 같은 글을 또 준다.
    private readonly HashSet<string> _receivedIds = new();

    private DatabaseReference _inbox;
    private DatabaseReference _presence;
    private DatabaseReference _connection;

    /// <summary>귓속말을 받았을 때. 차단한 사람의 글은 알리지 않는다.</summary>
    public event Action<Whisper> OnReceived;

    /// <summary>규칙이 막아서 더 받을 수 없을 때</summary>
    public event Action OnFailed;

    /// <summary>받기 시작하고, 내가 로비에 있다고 적는다. PlayerAccount.SendAsync 안에서 부른다.</summary>
    public void Connect()
    {
        FirebaseDatabase database = FirebaseDatabase.DefaultInstance;
        _inbox = database.GetReference($"{WhispersPath}/{PlayerAccount.UserId}");
        _inbox.ChildAdded += HandleChildAdded;
        _presence = database.GetReference($"{LobbyUsersPath}/{PlayerAccount.UserId}");
        _connection = database.GetReference(ConnectionPath);
        _connection.ValueChanged += HandleConnectionChanged;
    }

    /// <summary>받기를 멈추고, 로비에 없다고 적는다. 로비를 떠날 때 부른다.</summary>
    public void Disconnect()
    {
        if (_inbox == null) return;

        _inbox.ChildAdded -= HandleChildAdded;
        _connection.ValueChanged -= HandleConnectionChanged;
        WaitAsync(_presence.RemoveValueAsync(), "로비 떠남 적기");
        _inbox = null;
    }

    /// <summary>닉네임#숫자로 찾아서 보낸다. 보냈으면 null, 못 보냈으면 화면에 보여 줄 이유다. 예외는 나지 않는다.</summary>
    public async Task<string> SendAsync(string tag, string text)
    {
        if (FriendService.MyNumber == null)
        {
            // 전에 실패했으면 다시 받는다.
            _ = FriendService.ConnectAsync();
            return "내 #숫자를 아직 받지 못했어요. 잠시 후 다시 보내세요";
        }

        (FriendResult? error, string userId) = await FriendService.FindByTagAsync(tag);
        if (error is { } reason) return FriendService.GetMessage(reason);
        if (userId == PlayerAccount.UserId) return FriendService.GetMessage(FriendResult.Self);
        if (FriendService.IsBlocked(userId)) return FriendService.GetMessage(FriendResult.Blocked);

        Dictionary<string, object> values = new()
        {
            [UserIdKey] = PlayerAccount.UserId,
            [NicknameKey] = PlayerAccount.Nickname,
            [NumberKey] = FriendService.MyNumber,
            [TextKey] = text,
            [TimeKey] = ServerValue.Timestamp,
        };
        bool isInLobby = false;
        try
        {
            await PlayerAccount.SendAsync(async () =>
            {
                FirebaseDatabase database = FirebaseDatabase.DefaultInstance;
                isInLobby = (await database.GetReference($"{LobbyUsersPath}/{userId}").GetValueAsync()).Exists;
                if (isInLobby) await database.GetReference($"{WhispersPath}/{userId}").Push().SetValueAsync(values);
            });
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"귓속말 보내기 실패: {exception}");
            return FriendService.GetMessage(FriendResult.Failed);
        }
        return isInLobby ? null : $"{tag}님은 지금 로비에 없어요";
    }

    private void HandleChildAdded(object sender, ChildChangedEventArgs args)
    {
        if (args.DatabaseError != null)
        {
            Debug.LogWarning($"귓속말 받기 실패: {args.DatabaseError.Message}");
            Disconnect();
            OnFailed?.Invoke();
            return;
        }
        if (!_receivedIds.Add(args.Snapshot.Key)) return;

        WaitAsync(args.Snapshot.Reference.RemoveValueAsync(), "받은 귓속말 지우기");
        if (FriendService.IsBlocked(args.Snapshot.Child(UserIdKey).Value as string)) return;

        OnReceived?.Invoke(new Whisper(
            args.Snapshot.Child(NicknameKey).Value as string,
            args.Snapshot.Child(NumberKey).Value as string,
            args.Snapshot.Child(TextKey).Value as string));
    }

    // 연결이 끊기면 서버가 lobbyUsers에서 나를 지운다. 다시 연결될 때마다 새로 적는다.
    private void HandleConnectionChanged(object sender, ValueChangedEventArgs args)
    {
        if (args.DatabaseError != null || args.Snapshot.Value is not true) return;

        WaitAsync(_presence.OnDisconnect().RemoveValue(), "연결 끊김 예약");
        WaitAsync(_presence.SetValueAsync(ServerValue.Timestamp), "로비 들어옴 적기");
    }

    // 결과를 기다릴 필요가 없는 요청. 실패하면 로그만 남긴다.
    private static async void WaitAsync(Task request, string name)
    {
        try
        {
            await request;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"{name} 실패: {exception.Message}");
        }
    }
}
