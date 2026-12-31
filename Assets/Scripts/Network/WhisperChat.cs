using System;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// 채팅 입력을 귓속말과 전체 채팅으로 나눠 보내고, 받은 귓속말을 채팅 줄로 만든다.
/// 로비(LobbyChat)와 대기실(RoomChat)이 하나씩 만들어 쓴다.
/// </summary>
public class WhisperChat
{
    private const string Guide = "/w 닉네임#숫자 내용 으로 입력하세요";

    // 한글 자판에서 w를 누르면 ㅈ이 된다. 띄어쓰기를 빼먹은 귓속말이 전체 채팅으로 가지 않게 /w로 시작하면 모두 귓속말로 본다.
    private static readonly Regex Command = new(@"^/[wWㅈ]");
    private static readonly Regex Prefix = new(@"^/[wWㅈ]\s*(\S+?#[0-9]{4})(\s+|$)");

    private readonly WhisperService _service = new();

    private float _nextSendTime;

    public WhisperChat()
    {
        _service.OnReceived += HandleReceived;
        _service.OnFailed += () => AddNotice("귓속말에 연결하지 못했어요");
    }

    /// <summary>보내는 곳이 귓속말일 때 이름 없이 쓴 글을 받을 사람 (닉네임#숫자). 아직 없으면 null이다.</summary>
    public string Target { get; private set; }

    /// <summary>귓속말이나 알림이 생겼을 때</summary>
    public event Action<ChatLine> OnLineAdded;

    /// <summary>Target이 바뀌었을 때</summary>
    public event Action OnTargetChanged;

    /// <summary>귓속말 앞에 붙는 말을 만든다.</summary>
    public static string CreatePrefix(string tag) => $"/w {tag} ";

    /// <summary>글 앞의 "/w 닉네임#숫자 "가 차지하는 글자 수. 귓속말이 아니면 0이다. 입력 글자 수에서 뺄 때 쓴다.</summary>
    public static int GetPrefixLength(string text) => Prefix.Match(text).Length;

    /// <summary>귓속말을 받기 시작한다. PlayerAccount.SendAsync 안에서 부른다.</summary>
    public void Connect() => _service.Connect();

    /// <summary>귓속말 받기를 멈춘다.</summary>
    public void Disconnect() => _service.Disconnect();

    /// <summary>
    /// 채팅을 보낸다. /w로 시작하거나 isWhisperMode가 true면 귓속말이고, 아니면 sendToAll로 넘긴다.
    /// 비어 있거나, 방금 보냈거나, 귓속말을 받을 사람을 알 수 없으면 보내지 않고 false다.
    /// </summary>
    public bool TrySend(string text, bool isWhisperMode, Action<string> sendToAll)
    {
        text = text.TrimStart();
        bool isCommand = Command.IsMatch(text);
        string target = null;
        if (isCommand)
        {
            Match prefix = Prefix.Match(text);
            if (prefix.Success) target = prefix.Groups[1].Value;
            text = text[prefix.Length..];
        }
        else if (isWhisperMode)
        {
            target = Target;
        }

        bool isWhisper = isCommand || isWhisperMode;
        text = RoomChat.Clean(text);
        // 테스트용 버튼으로 들어온 대기실에서는 로그인하지 않았을 수 있다.
        if (isWhisper && PlayerAccount.UserId == null)
        {
            AddNotice("로그인해야 귓속말을 쓸 수 있어요");
            return false;
        }
        if (isWhisper && (target == null || text.Length == 0))
        {
            AddNotice(Guide);
            return false;
        }
        if (text.Length == 0 || Time.unscaledTime < _nextSendTime) return false;

        _nextSendTime = Time.unscaledTime + RoomChat.SendInterval;
        if (isWhisper) Send(target, text);
        else sendToAll(text);
        return true;
    }

    // 내가 보낸 귓속말은 나에게 오지 않으므로 보낸 뒤에 직접 보여 준다.
    private async void Send(string target, string text)
    {
        // 답을 기다리는 동안 이어서 쓴 글이 앞사람에게 가지 않게 먼저 바꾼다.
        SetTarget(target);
        string error = await _service.SendAsync(target, text);
        if (error != null)
        {
            AddNotice(error);
            return;
        }

        OnLineAdded?.Invoke(new ChatLine($"[귓속말] {target[..target.LastIndexOf('#')]}님에게: {text}", false, true, true));
    }

    private void HandleReceived(Whisper whisper)
    {
        // 쓰는 도중에 다른 사람의 귓속말이 와도 받을 사람이 바뀌지 않게, 아직 없을 때만 정한다.
        if (Target == null) SetTarget($"{whisper.Nickname}#{whisper.Number}");
        OnLineAdded?.Invoke(new ChatLine($"[귓속말] {whisper.Nickname}님: {RoomChat.Clean(whisper.Text)}", false, false, true));
    }

    private void SetTarget(string tag)
    {
        Target = tag;
        OnTargetChanged?.Invoke();
    }

    private void AddNotice(string text) => OnLineAdded?.Invoke(new ChatLine(text, true, false));
}
