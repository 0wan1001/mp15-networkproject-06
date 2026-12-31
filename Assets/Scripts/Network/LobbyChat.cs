using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Firebase.Database;
using UnityEngine;

/// <summary>
/// 로비 전체 채팅. 로비에서는 방에 접속하지 않으므로 Firebase Realtime Database로 주고받는다.
/// 저장 위치는 lobbyChat/(글 ID)이다. 로비에 들어오면 최근 글을 먼저 받고, 그 뒤로 새 글을 받는다.
/// /w로 시작하는 글은 WhisperService로 한 사람에게만 보낸다.
/// </summary>
public class LobbyChat : MonoBehaviour
{
    private const int HistoryCount = 20; // 줄. 로비에 들어왔을 때 보여 주는 지난 글
    private const string ChatPath = "lobbyChat";
    private const string UserIdKey = "userId";
    private const string NicknameKey = "nickname";
    private const string TextKey = "text";
    private const string TimeKey = "time"; // 서버가 받은 시각. 콘솔에서 오래된 글을 지울 때 본다
    private const string WhisperGuide = "/w 닉네임#숫자 내용 으로 입력하세요";

    // 한글 자판에서 w를 누르면 ㅈ이 된다. 띄어쓰기를 빼먹은 귓속말이 전체 채팅으로 가지 않게 /w로 시작하면 모두 귓속말로 본다.
    private static readonly Regex WhisperCommand = new(@"^/[wWㅈ]");
    private static readonly Regex WhisperPrefix = new(@"^/[wWㅈ]\s*(\S+?#[0-9]{4})(\s+|$)");

    // 이미 보여 준 글의 ID. 다시 연결되거나 실패한 글이 빠지면 Firebase가 같은 글을 또 준다.
    private readonly HashSet<string> _shownIds = new();

    private readonly WhisperService _whisper = new();

    private Query _query;
    private float _nextSendTime;

    /// <summary>글을 주고받을 수 있으면 true</summary>
    public bool IsConnected => _query != null;

    /// <summary>보내는 곳이 귓속말일 때 이름 없이 쓴 글을 받을 사람 (닉네임#숫자). 아직 없으면 null이다.</summary>
    public string WhisperTarget { get; private set; }

    /// <summary>새 줄이 생겼을 때</summary>
    public event Action<ChatLine> OnLineAdded;

    /// <summary>WhisperTarget이 바뀌었을 때</summary>
    public event Action OnWhisperTargetChanged;

    private void Start()
    {
        _whisper.OnReceived += HandleWhisperReceived;
        _whisper.OnFailed += HandleWhisperFailed;
        if (PlayerAccount.UserId != null) Connect();
    }

    private void OnDestroy()
    {
        Disconnect();
        _whisper.Disconnect();
    }

    /// <summary>귓속말 앞에 붙는 말을 만든다.</summary>
    public static string CreateWhisperPrefix(string tag) => $"/w {tag} ";

    /// <summary>글 앞의 "/w 닉네임#숫자 "가 차지하는 글자 수. 귓속말이 아니면 0이다. 입력 글자 수에서 뺄 때 쓴다.</summary>
    public static int GetWhisperPrefixLength(string text) => WhisperPrefix.Match(text).Length;

    /// <summary>
    /// 채팅을 보낸다. /w로 시작하거나 isWhisperMode가 true면 귓속말이다.
    /// 비어 있거나, 방금 보냈거나, 귓속말을 받을 사람을 알 수 없으면 보내지 않고 false다.
    /// </summary>
    public bool TrySend(string text, bool isWhisperMode)
    {
        text = text.TrimStart();
        bool isCommand = WhisperCommand.IsMatch(text);
        string target = null;
        if (isCommand)
        {
            Match prefix = WhisperPrefix.Match(text);
            if (prefix.Success) target = prefix.Groups[1].Value;
            text = text[prefix.Length..];
        }
        else if (isWhisperMode)
        {
            target = WhisperTarget;
        }

        bool isWhisper = isCommand || isWhisperMode;
        text = RoomChat.Clean(text);
        if (isWhisper && (target == null || text.Length == 0))
        {
            AddNotice(WhisperGuide);
            return false;
        }
        if (text.Length == 0 || Time.unscaledTime < _nextSendTime) return false;

        _nextSendTime = Time.unscaledTime + RoomChat.SendInterval;
        if (isWhisper) SendWhisper(target, text);
        else Send(text);
        return true;
    }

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
                _whisper.Connect();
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

    // 내가 보낸 귓속말은 나에게 오지 않으므로 보낸 뒤에 직접 보여 준다.
    private async void SendWhisper(string target, string text)
    {
        // 답을 기다리는 동안 이어서 쓴 글이 앞사람에게 가지 않게 먼저 바꾼다.
        SetWhisperTarget(target);
        string error = await _whisper.SendAsync(target, text);
        if (this == null) return;
        if (error != null)
        {
            AddNotice(error);
            return;
        }

        OnLineAdded?.Invoke(new ChatLine($"[귓속말] {target[..target.LastIndexOf('#')]}님에게: {text}", false, true, true));
    }

    private void HandleWhisperReceived(Whisper whisper)
    {
        string tag = $"{whisper.Nickname}#{whisper.Number}";
        // 쓰는 도중에 다른 사람의 귓속말이 와도 받을 사람이 바뀌지 않게, 아직 없을 때만 정한다.
        if (WhisperTarget == null) SetWhisperTarget(tag);
        OnLineAdded?.Invoke(new ChatLine($"[귓속말] {whisper.Nickname}님: {RoomChat.Clean(whisper.Text)}", false, false, true));
    }

    private void HandleWhisperFailed() => AddNotice("귓속말에 연결하지 못했어요");

    private void SetWhisperTarget(string tag)
    {
        WhisperTarget = tag;
        OnWhisperTargetChanged?.Invoke();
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
