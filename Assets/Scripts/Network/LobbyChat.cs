using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Database;
using UnityEngine;

/// <summary>
/// 로비 전체 채팅. 로비에서는 방에 접속하지 않으므로 Firebase Realtime Database로 주고받는다.
/// 저장 위치는 lobbyChat/(글 ID)이다. 로비에 들어오면 최근 글을 먼저 받고, 그 뒤로 새 글을 받는다.
/// 귓속말은 WhisperChat이 맡는다.
/// </summary>
public class LobbyChat : MonoBehaviour
{
    private const int HistoryCount = 20; // 줄. 로비에 들어왔을 때 보여 주는 지난 글
    private const string ChatPath = "lobbyChat";
    private const string UserIdKey = "userId";
    private const string NicknameKey = "nickname";
    private const string TextKey = "text";
    private const string TimeKey = "time"; // 서버가 받은 시각. 콘솔에서 오래된 글을 지울 때 본다

    // 이미 보여 준 글의 ID. 다시 연결되거나 실패한 글이 빠지면 Firebase가 같은 글을 또 준다.
    private readonly HashSet<string> _shownIds = new();

    private Query _query;

    /// <summary>글을 주고받을 수 있으면 true</summary>
    public bool IsConnected => _query != null;

    /// <summary>귓속말</summary>
    public WhisperChat Whisper { get; } = new();

    /// <summary>새 줄이 생겼을 때</summary>
    public event Action<ChatLine> OnLineAdded;

    private void Start()
    {
        Whisper.OnLineAdded += line => OnLineAdded?.Invoke(line);
        if (PlayerAccount.UserId != null) Connect();
    }

    private void OnDestroy()
    {
        Disconnect();
        Whisper.Disconnect();
    }

    /// <summary>채팅이나 귓속말을 보낸다. 보내지 않았으면 false다. 자세한 것은 WhisperChat.TrySend를 본다.</summary>
    public bool TrySend(string text, bool isWhisperMode) => Whisper.TrySend(text, isWhisperMode, Send);

    private async void Connect()
    {
        // 차단한 사람의 지난 글이 보이지 않게 차단 목록을 먼저 받는다. 실패해도 채팅은 연결한다.
        await FriendService.ConnectAsync();
        try
        {
            await PlayerAccount.SendAsync(() =>
            {
                // 기다리는 동안 로비를 떠났을 수 있다.
                if (this == null) return Task.CompletedTask;

                _query = FirebaseDatabase.DefaultInstance.GetReference(ChatPath).LimitToLast(HistoryCount);
                _query.ChildAdded += HandleChildAdded;
                Whisper.Connect();
                return Task.CompletedTask;
            });
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"로비 채팅 연결 실패: {exception}");
            if (this != null) AddNotice("채팅에 연결하지 못했어요");
        }
    }

    private void Disconnect()
    {
        if (_query == null) return;
        _query.ChildAdded -= HandleChildAdded;
        _query = null;
    }

    // 보낸 글은 HandleChildAdded로 나에게도 온다.
    private async void Send(string text)
    {
        Dictionary<string, object> values = new()
        {
            [UserIdKey] = PlayerAccount.UserId,
            [NicknameKey] = PlayerAccount.Nickname,
            [TextKey] = text,
            [TimeKey] = ServerValue.Timestamp,
        };
        try
        {
            await PlayerAccount.SendAsync(() =>
                FirebaseDatabase.DefaultInstance.GetReference(ChatPath).Push().SetValueAsync(values));
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"로비 채팅 보내기 실패: {exception}");
            if (this != null) AddNotice("방금 쓴 글을 보내지 못했어요");
        }
    }

    private void HandleChildAdded(object sender, ChildChangedEventArgs args)
    {
        // 규칙이 막으면 여기로 온다. 이 뒤로는 새 글이 오지 않는다.
        if (args.DatabaseError != null)
        {
            Debug.LogWarning($"로비 채팅 받기 실패: {args.DatabaseError.Message}");
            Disconnect();
            AddNotice("채팅에 연결하지 못했어요");
            return;
        }
        if (!_shownIds.Add(args.Snapshot.Key)) return;

        string userId = args.Snapshot.Child(UserIdKey).Value as string;
        if (FriendService.IsHiddenInLobby(userId)) return;

        string nickname = args.Snapshot.Child(NicknameKey).Value as string;
        string text = RoomChat.Clean(args.Snapshot.Child(TextKey).Value as string);
        bool isMine = userId == PlayerAccount.UserId;
        OnLineAdded?.Invoke(new ChatLine($"[{nickname}]: {text}", false, isMine));
    }

    private void AddNotice(string text) => OnLineAdded?.Invoke(new ChatLine(text, true, false));
}
