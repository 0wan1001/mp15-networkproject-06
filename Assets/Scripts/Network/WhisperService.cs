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
/// 로비나 대기실에 있는 두 사람의 귓속말. 서로 다른 방에 있어도 된다. Firebase Realtime Database로 주고받고, 받은 사람이 바로 지운다.
/// 받는 사람이 어디 있는지는 RoomPresence로 확인한다. WhisperChat이 만든다.
/// </summary>
public class WhisperService
{
    private const string WhispersPath = "whispers"; // whispers/(받는 사람 ID)/(글 ID)
    private const string UserIdKey = "userId";
    private const string NicknameKey = "nickname";
    private const string NumberKey = "number";
    private const string TextKey = "text";
    private const string TimeKey = "time";

    // 이미 받은 글의 ID. 지우기 전에 다시 연결되면 Firebase가 같은 글을 또 준다.
    private readonly HashSet<string> _receivedIds = new();

    private DatabaseReference _inbox;

    /// <summary>귓속말을 받았을 때. 차단한 사람의 글은 알리지 않는다.</summary>
    public event Action<Whisper> OnReceived;

    /// <summary>규칙이 막아서 더 받을 수 없을 때</summary>
    public event Action OnFailed;

    /// <summary>받기 시작한다. 이미 받는 중이면 아무것도 하지 않는다. PlayerAccount.SendAsync 안에서 부른다.</summary>
    public void Connect()
    {
        if (_inbox != null) return;

        _inbox = FirebaseDatabase.DefaultInstance.GetReference($"{WhispersPath}/{PlayerAccount.UserId}");
        _inbox.ChildAdded += HandleChildAdded;
    }

    /// <summary>받기를 멈춘다. 로비나 대기실을 떠날 때 부른다.</summary>
    public void Disconnect()
    {
        if (_inbox == null) return;

        _inbox.ChildAdded -= HandleChildAdded;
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
        if (FriendService.IsBlockedBy(userId)) return "이 유저에게는 귓속말을 보낼 수 없어요";

        Dictionary<string, object> values = new()
        {
            [UserIdKey] = PlayerAccount.UserId,
            [NicknameKey] = PlayerAccount.Nickname,
            [NumberKey] = FriendService.MyNumber,
            [TextKey] = text,
            [TimeKey] = ServerValue.Timestamp,
        };
        UserPlace place = UserPlace.None;
        try
        {
            await PlayerAccount.SendAsync(async () =>
            {
                place = await RoomPresence.FindPlaceAsync(userId);
                if (place is UserPlace.Lobby or UserPlace.Room)
                    await FirebaseDatabase.DefaultInstance.GetReference($"{WhispersPath}/{userId}").Push().SetValueAsync(values);
            });
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"귓속말 보내기 실패: {exception}");
            return FriendService.GetMessage(FriendResult.Failed);
        }
        return place switch
        {
            UserPlace.None => $"{tag}님은 지금 접속해 있지 않아요",
            UserPlace.Game => $"{tag}님은 지금 게임 중이라 귓속말을 받을 수 없어요",
            _ => null,
        };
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
