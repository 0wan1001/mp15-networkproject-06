using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>채팅창의 한 줄. 알림이면 보낸 사람이 없다.</summary>
public readonly struct ChatLine
{
    public ChatLine(string text, bool isNotice, bool isMine, bool isWhisper = false)
    {
        Text = text;
        IsNotice = isNotice;
        IsMine = isMine;
        IsWhisper = isWhisper;
    }

    /// <summary>화면에 보일 글. 채팅이면 앞에 [닉네임]이 붙어 있다.</summary>
    public string Text { get; }

    /// <summary>입장, 퇴장 같은 알림이면 true</summary>
    public bool IsNotice { get; }

    /// <summary>내가 보낸 채팅이면 true</summary>
    public bool IsMine { get; }

    /// <summary>주고받은 귓속말이면 true.</summary>
    public bool IsWhisper { get; }
}

/// <summary>
/// 대기실 채팅. 호스트가 받아서 확인한 뒤 모두에게 전달한다. 입장, 퇴장 알림은 각 PC가 슬롯을 보고 만든다.
/// 귓속말은 WhisperChat이 맡고, 나에게만 보인다. 게임 중에는 받지 않는다.
/// PlayerNumbers 프리팹에 함께 붙어 있어서 게임에 갔다 와도 채팅이 남는다.
/// </summary>
[RequireComponent(typeof(RoomSlots))]
public class RoomChat : NetworkBehaviour
{
    /// <summary>한 번에 보낼 수 있는 글자 수 (자)</summary>
    public const int MaxLength = 50;

    /// <summary>남겨 두는 줄 수 (줄)</summary>
    public const int MaxLines = 50;

    /// <summary>한 번 보내고 다시 보낼 수 있을 때까지의 시간 (초). 도배 방지</summary>
    public const float SendInterval = 1f;

    private const float IntervalTolerance = 0.2f; // 초. 네트워크 지연으로 간격이 줄어 도착해도 받아 준다

    private readonly List<ChatLine> _lines = new();

    // 지금 방에 있다고 알고 있는 사람 (플레이어 번호, 닉네임). 슬롯과 비교해서 입장과 퇴장을 찾는다.
    private readonly Dictionary<int, string> _members = new();

    // 호스트만 쓴다. 마지막으로 채팅을 받은 시각 (접속 ID, 초)
    private readonly Dictionary<ulong, float> _lastReceivedTimes = new();

    private PlayerNumbers _numbers;
    private RoomSlots _slots;
    private bool _isInGame;
    private bool _canWhisper; // 귓속말에 연결했으면 true

    /// <summary>접속 중일 때만 있다. 접속 전과 나간 뒤에는 null이다.</summary>
    public static RoomChat Instance { get; private set; }

    /// <summary>새 줄이 생겼을 때</summary>
    public static event Action<ChatLine> OnLineAdded;

    /// <summary>지금까지의 채팅과 알림. 오래된 것부터 최대 MaxLines줄이다.</summary>
    public IReadOnlyList<ChatLine> Lines => _lines;

    /// <summary>귓속말을 받을 사람이 바뀌었을 때</summary>
    public static event Action OnWhisperTargetChanged;

    /// <summary>귓속말</summary>
    public WhisperChat Whisper { get; } = new();

    private void Awake()
    {
        _numbers = GetComponent<PlayerNumbers>();
        _slots = GetComponent<RoomSlots>();
        // 보낸 결과를 기다리는 동안 방을 나갔으면 다음 방의 채팅창에 뜨지 않게 버린다.
        Whisper.OnLineAdded += line =>
        {
            if (this != null && IsSpawned) AddLine(line);
        };
        Whisper.OnTargetChanged += () => OnWhisperTargetChanged?.Invoke();
    }

    public override void OnNetworkSpawn()
    {
        Instance = this;
        // 내가 들어오기 전부터 있던 사람은 알리지 않는다.
        for (int number = 1; number <= PlayerNumbers.MaxPlayers; number++)
        {
            if (_slots.TryGetSlot(number, out RoomSlot slot)) _members[number] = slot.Nickname.ToString();
        }
        RoomSlots.OnChanged += UpdateMembers;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        _isInGame = SceneManager.GetActiveScene().name == SceneFlow.Game;
        if (PlayerAccount.UserId != null) ConnectWhisper();
    }

    public override void OnNetworkDespawn()
    {
        if (Instance == this) Instance = null;
        RoomSlots.OnChanged -= UpdateMembers;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (!_canWhisper) return;

        _canWhisper = false;
        Whisper.Disconnect();
        RoomPresence.Remove();
    }

    /// <summary>채팅이나 귓속말을 보낸다. 보내지 않았으면 false다. 자세한 것은 WhisperChat.TrySend를 본다.</summary>
    public bool TrySend(string text, bool isWhisperMode) =>
        Whisper.TrySend(text, isWhisperMode, message => SendRpc(message));

    private async void ConnectWhisper()
    {
        // 로비에서 이미 받았으면 바로 끝난다.
        await FriendService.ConnectAsync();
        try
        {
            await PlayerAccount.SendAsync(() =>
            {
                // 기다리는 동안 방을 나갔을 수 있다.
                if (this == null || !IsSpawned) return Task.CompletedTask;

                _canWhisper = true;
                UpdatePlace();
                return Task.CompletedTask;
            });
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"대기실 귓속말 연결 실패: {exception}");
            if (this != null && IsSpawned) AddLine(new ChatLine("귓속말에 연결하지 못했어요", true, false));
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;

        _isInGame = scene.name == SceneFlow.Game;
        if (_canWhisper) UpdatePlace();
    }

    // 게임 화면에는 채팅창이 없다. 그동안 온 귓속말이 묻히지 않게 받지 않고, 보내는 사람에게 게임 중이라고 알린다.
    private void UpdatePlace()
    {
        RoomPresence.Write(_isInGame);
        if (_isInGame) Whisper.Disconnect();
        else Whisper.Connect();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SendRpc(string text, RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        int number = _numbers.GetNumber(clientId);
        text = Clean(text);
        if (text.Length == 0 || !_slots.TryGetSlot(number, out _)) return;

        float now = Time.unscaledTime;
        if (_lastReceivedTimes.TryGetValue(clientId, out float lastTime)
            && now - lastTime < SendInterval - IntervalTolerance) return;

        _lastReceivedTimes[clientId] = now;
        ReceiveRpc(number, text);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ReceiveRpc(int number, string text)
    {
        if (!_slots.TryGetSlot(number, out RoomSlot slot)) return;
        // 차단한 사람의 글은 내 화면에서만 숨긴다.
        if (FriendService.IsBlocked(slot.UserId.ToString())) return;
        AddLine(new ChatLine($"[{slot.Nickname}]: {Clean(text)}", false, number == _numbers.LocalNumber));
    }

    // 슬롯은 캐릭터나 준비가 바뀔 때도 알리므로, 사람이 바뀐 칸만 찾는다.
    private void UpdateMembers()
    {
        if (!IsSpawned || RoomSlots.Instance == null) return;

        for (int number = 1; number <= PlayerNumbers.MaxPlayers; number++)
        {
            string newNickname = _slots.TryGetSlot(number, out RoomSlot slot) ? slot.Nickname.ToString() : null;
            _members.TryGetValue(number, out string oldNickname);
            if (newNickname == oldNickname) continue;

            if (oldNickname != null)
            {
                _members.Remove(number);
                AddLine(new ChatLine($"{oldNickname}님이 퇴장했습니다", true, false));
            }
            if (newNickname == null) continue;

            _members[number] = newNickname;
            // 내가 들어온 것은 나에게 알리지 않는다.
            if (number != _numbers.LocalNumber) AddLine(new ChatLine($"{newNickname}님이 입장했습니다", true, false));
        }
    }

    private void AddLine(ChatLine line)
    {
        if (_lines.Count == MaxLines) _lines.RemoveAt(0);
        _lines.Add(line);
        OnLineAdded?.Invoke(line);
    }

    /// <summary>줄바꿈을 없애고 최대 글자 수로 자른 뒤 금지어를 가린다. 로비 채팅도 쓴다.</summary>
    public static string Clean(string text)
    {
        // 조작된 참가자가 null을 보낼 수 있다.
        if (text == null) return string.Empty;

        text = text.Replace('\n', ' ').Replace('\r', ' ').Trim();
        return BannedWords.Mask(text.Length <= MaxLength ? text : text[..MaxLength]);
    }
}
