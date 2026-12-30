using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>방 만들기, 입장의 결과. Ignored는 다른 일을 처리하는 중이거나 이미 방에 있어서 아무것도 하지 않았다는 뜻이다.</summary>
public enum RoomResult
{
    Success,
    Ignored,
    Full,
    InGame,
    CodeNotFound,
    RoomGone,
    ConnectionFailed,
}

/// <summary>직접 나가지 않았는데 로비로 돌아온 이유. None은 그런 일이 없었다는 뜻이다.</summary>
public enum RoomLostReason
{
    None,
    Disconnected,
    HostLeft,
}

/// <summary>방 리스트에 보여 줄 방 하나의 정보. RoomService.GetRoomsAsync로 받는다.</summary>
public readonly struct RoomInfo
{
    public RoomInfo(string id, RoomSettings settings, int playerCount, int maxPlayers, bool isInGame)
    {
        Id = id;
        Settings = settings;
        PlayerCount = playerCount;
        MaxPlayers = maxPlayers;
        IsInGame = isInGame;
    }

    /// <summary>방을 구분하는 값. 방 코드와 다르며 RoomService.JoinByIdAsync에 넘긴다.</summary>
    public string Id { get; }

    /// <summary>제목, 맵, 모드, 아이템 여부</summary>
    public RoomSettings Settings { get; }

    /// <summary>지금 인원 (명)</summary>
    public int PlayerCount { get; }

    /// <summary>최대 인원 (명)</summary>
    public int MaxPlayers { get; }

    /// <summary>게임 중이라 들어갈 수 없는지</summary>
    public bool IsInGame { get; }
}

/// <summary>
/// 방 만들기, 코드 입장, 나가기, 입장 막기와 방 정보. 방에 관한 일은 여기 있는 함수만 쓴다.
/// Netcode 시작과 종료는 세션이 하므로 StartHost, StartClient를 직접 부르지 않는다.
/// </summary>
public static class RoomService
{
    private const string MapKey = "map";
    private const string ModeKey = "mode";
    private const string ItemsKey = "items";
    private const string InGameKey = "inGame";

    // 꽉 참, 잠김, 잘못된 글자는 SessionError가 모두 Unknown이라 서비스가 보낸 문장으로만 구분된다 (2.6.0에서 확인).
    // Multiplayer Services 패키지를 올리면 Docs/Tech/room-session.md의 표대로 다시 확인한다.
    private const string FullMessage = "session is full";
    private const string LockedMessage = "session is locked";
    private const string InvalidCharacterMessage = "invalid character";
    private const string InvalidCodeMessage = "failed validation";

    // 방장이 정상으로 나갈 때 Netcode가 참가자에게 보내는 끊김 이유 (2.14.0). 패키지를 올리면 다시 확인한다.
    private const string HostLeftMessage = "host shutting down";

    // 도쿄. 지정하지 않으면 방을 만들 때마다 가장 빠른 지역을 재느라 0.7초 넘게 더 걸린다. 한국 지역은 없다.
    private const string RelayRegion = "asia-northeast1";

    private static ISession _session;
    private static Task _signInTask;
    private static RoomLostReason _lostReason;

    /// <summary>방 정보를 읽을 수 있게 되었을 때와 바뀌었을 때</summary>
    public static event Action OnRoomChanged;

    /// <summary>내가 누르지 않았는데 로비로 가게 될 때 로딩창에 띄우는 글</summary>
    public const string LobbyMoveMessage = "로비로 이동하는 중";

    /// <summary>만들기, 입장, 나가기, 입장 막기를 처리하는 중인지. 그동안 버튼을 잠근다.</summary>
    public static bool IsBusy { get; private set; }

    /// <summary>방에 들어와 있는지. 참가자는 대기실 화면이 먼저 열리고 조금 뒤에 true가 될 수 있다.</summary>
    public static bool IsInRoom => _session != null;

    /// <summary>방 코드. 방에 있을 때만 읽는다.</summary>
    public static string Code => _session.Code;

    /// <summary>게임 중인지. 방에 있을 때만 읽는다.</summary>
    public static bool IsInGame => ReadFlag(_session.Properties, InGameKey);

    /// <summary>제목, 맵, 모드, 아이템 여부. 방에 있을 때만 읽는다.</summary>
    public static RoomSettings Settings => ReadSettings(_session.Name, _session.Properties);

    /// <summary>방에 빨리 들어가도록 미리 로그인해 둔다. LobbyUI가 부른다. 실패하면 방에 들어갈 때 다시 한다.</summary>
    public static async Task PrepareAsync()
    {
        try
        {
            await SignInAsync();
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"미리 로그인 실패: {exception}");
        }
    }

    /// <summary>방을 만들고 대기실로 간다. 부른 사람이 방장이 된다.</summary>
    public static Task<RoomResult> CreateAsync(RoomSettings settings) => EnterAsync(async () =>
    {
        SessionOptions options = new SessionOptions
        {
            Name = MakeTitle(settings.Title),
            MaxPlayers = PlayerNumbers.MaxPlayers,
            SessionProperties = new Dictionary<string, SessionProperty>
            {
                [MapKey] = new(settings.MapNumber.ToString()),
                [ModeKey] = new(((int)settings.Mode).ToString()),
                [ItemsKey] = MakeFlag(settings.HasItems),
                [InGameKey] = MakeFlag(false),
            },
        }.WithRelayNetwork(RelayRegion);
        SetSession(await MultiplayerService.Instance.CreateSessionAsync(options));
        SceneFlow.LoadForEveryone(SceneFlow.Room);
    });

    /// <summary>방 코드로 들어간다. 소문자와 앞뒤 공백도 받는다. 대기실 화면은 방장을 따라 열린다.</summary>
    public static Task<RoomResult> JoinByCodeAsync(string code)
    {
        string normalizedCode = code.Trim().ToUpperInvariant();
        if (normalizedCode.Length == 0) return Task.FromResult(RoomResult.CodeNotFound);

        return EnterAsync(async () =>
            SetSession(await MultiplayerService.Instance.JoinSessionByCodeAsync(normalizedCode)));
    }

    /// <summary>방 리스트에서 고른 방으로 들어간다. id는 RoomInfo.Id다. 대기실 화면은 방장을 따라 열린다.</summary>
    public static async Task<RoomResult> JoinByIdAsync(string id)
    {
        RoomResult result = await EnterAsync(async () =>
            SetSession(await MultiplayerService.Instance.JoinSessionByIdAsync(id)));
        // 코드를 넣은 것이 아니므로 "코드에 맞는 방이 없습니다"로 안내하지 않는다.
        return result == RoomResult.CodeNotFound ? RoomResult.RoomGone : result;
    }

    /// <summary>
    /// 열린 방을 가져온다. 게임 중인 방은 넣고, 대기 중인데 꽉 찬 방은 뺀다. 실패하면 null이다.
    /// 1초 안에 다시 부르면 서비스가 거절하므로 부르는 쪽에서 간격을 둔다.
    /// </summary>
    public static async Task<List<RoomInfo>> GetRoomsAsync()
    {
        try
        {
            await SignInAsync();
            QuerySessionsResults results = await MultiplayerService.Instance.QuerySessionsAsync(new QuerySessionsOptions());

            List<RoomInfo> rooms = new();
            foreach (ISessionInfo info in results.Sessions)
            {
                bool isInGame = ReadFlag(info.Properties, InGameKey);
                if (info.AvailableSlots == 0 && !isInGame) continue;

                rooms.Add(new RoomInfo(
                    info.Id,
                    ReadSettings(info.Name, info.Properties),
                    info.MaxPlayers - info.AvailableSlots,
                    info.MaxPlayers,
                    isInGame));
            }
            return rooms;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"방 리스트 조회 실패: {exception}");
            return null;
        }
    }

    /// <summary>게임 화면의 나가기가 부른다. 게임 중이면 패배로 저장한 뒤 나간다. 인터넷이 느리면 15초까지 걸린다.</summary>
    public static async Task LeaveMatchAsync()
    {
        if (IsBusy || !IsInRoom) return;

        // 저장하는 동안 다시 눌러도 한 번만 나간다.
        IsBusy = true;
        LoadingScreenUI.Instance.CoverUntilLobby("게임에서 나가는 중");
        // 방장이 나가면 모두 로비로 가야 하므로 같이 가린다. 접속이 이미 끊겼으면 보낼 수 없다.
        if (LoadingScreen.Instance != null) LoadingScreen.Instance.NotifyHostLeaving();
        // 저장이 바로 끝나도 안내를 읽을 시간은 준다.
        await Task.WhenAll(PlayerRecord.LoseMatchAsync(), LoadingScreenUI.Instance.WaitLeaveShownAsync());
        IsBusy = false;
        await LeaveAsync();
    }

    /// <summary>방에서 나가 로비로 간다. 방장이면 방을 없앤다. 게임 화면에서는 LeaveMatchAsync를 부른다.</summary>
    public static async Task LeaveAsync()
    {
        if (IsBusy || !IsInRoom) return;

        IsBusy = true;
        ISession session = _session;
        SetSession(null);
        try
        {
            await CloseSessionAsync(session);
        }
        catch (Exception exception)
        {
            // 인터넷이 끊겨 요청이 실패해도 내 PC는 접속을 끊고 로비로 가야 한다.
            Debug.LogWarning($"방 나가기 요청 실패: {exception}");
            NetworkManager.Singleton.Shutdown();
        }
        finally
        {
            IsBusy = false;
        }
        SceneFlow.LoadLocal(SceneFlow.Lobby);
    }

    /// <summary>접속이 끊기면 방을 정리하고 로비로 간다. NetworkBootstrap이 부른다. 직접 나갔을 때는 아무것도 하지 않는다.</summary>
    public static async Task HandleConnectionLostAsync()
    {
        // 입장 중에 끊기면 처리가 끝나야 방에 있는지 알 수 있다.
        // 게임을 끌 때도 불리므로 적어도 한 프레임은 기다려서 끄는 중인지 확인한다.
        do await Task.Yield(); while (IsBusy);
        if (Application.exitCancellationToken.IsCancellationRequested || !IsInRoom) return;

        _lostReason = HasHostLeft() ? RoomLostReason.HostLeft : RoomLostReason.Disconnected;
        // 방장 때문에 끝난 판은 참가자에게 기록하지 않는다. 방장이 끊긴 판은 표시를 남겨 패배가 되게 한다.
        if (!_session.IsHost) PlayerRecord.CancelMatch();
        LoadingScreenUI.Instance.CoverUntilLobby(LobbyMoveMessage);
        // 기다리는 동안 나가기를 눌러도 한 번만 나간다.
        IsBusy = true;
        await LoadingScreenUI.Instance.WaitLeaveShownAsync();
        IsBusy = false;
        await LeaveAsync();
    }

    /// <summary>방을 잃고 로비로 돌아온 이유. 안내가 한 번만 뜨도록 읽으면 지워진다. LobbyUI가 부른다.</summary>
    public static RoomLostReason TakeLostReason()
    {
        RoomLostReason reason = _lostReason;
        _lostReason = RoomLostReason.None;
        return reason;
    }

    /// <summary>방을 "게임 중"으로 바꾸고 새 입장을 막는다. 방장이 게임을 시작하기 전에 부른다. 실패하면 false다.</summary>
    public static Task<bool> CloseEntryAsync() => SetInGameAsync(true);

    /// <summary>방을 "대기 중"으로 바꾸고 입장을 다시 연다. 방장이 대기실로 돌아온 뒤에 부른다. 실패하면 false다.</summary>
    public static Task<bool> OpenEntryAsync() => SetInGameAsync(false);

    /// <summary>
    /// 제목, 맵, 모드, 아이템 여부를 바꿔 저장한다. 방장만 부른다. 실패하면 원래 값으로 되돌리고 false다.
    /// 준비 해제와 팀 나누기는 하지 않으므로 화면에서는 RoomSlots.ChangeSettingsAsync를 부른다.
    /// </summary>
    public static async Task<bool> SaveSettingsAsync(RoomSettings settings)
    {
        if (IsBusy || !IsInRoom) return false;

        IsBusy = true;
        IHostSession session = _session.AsHost();
        RoomSettings oldSettings = Settings;
        try
        {
            SetSettings(session, settings);
            await session.SavePropertiesAsync();
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"방 설정 변경 실패: {exception}");
            // 서버에 저장되지 않았으므로 내 PC의 값도 되돌린다.
            SetSettings(session, oldSettings);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>실패 이유를 화면에 보여 줄 문구로 바꾼다.</summary>
    public static string GetMessage(RoomResult result) => result switch
    {
        RoomResult.Full => "방이 가득 찼습니다",
        RoomResult.InGame => "이미 게임 중인 방입니다",
        RoomResult.CodeNotFound => "코드에 맞는 방이 없습니다",
        RoomResult.RoomGone => "이미 사라진 방입니다. 목록을 새로 고칩니다",
        RoomResult.ConnectionFailed => "서버에 연결하지 못했습니다",
        _ => string.Empty,
    };

    // 끊김 이유와 방 삭제 소식 중 무엇이 먼저 올지 몰라서 둘 다 본다.
    private static bool HasHostLeft() =>
        _session.State == SessionState.Deleted || NetworkManager.Singleton.DisconnectReason.Contains(HostLeftMessage);

    private static async Task<RoomResult> EnterAsync(Func<Task> enter)
    {
        // 버튼을 연달아 눌러도 방이 하나만 생기게 한다.
        if (IsBusy || IsInRoom) return RoomResult.Ignored;

        IsBusy = true;
        try
        {
            await SignInAsync();
            // 인터넷이 끊긴 채 나간 방은 서비스에 남아서 새 방에 못 들어가게 막는다. 먼저 정리한다.
            foreach (ISession leftover in new List<ISession>(MultiplayerService.Instance.Sessions.Values))
            {
                await CloseSessionAsync(leftover);
            }
            await enter();
            return RoomResult.Success;
        }
        catch (Exception exception)
        {
            RoomResult result = ToResult(exception);
            if (result == RoomResult.ConnectionFailed) Debug.LogWarning($"방 접속 실패: {exception}");
            // 대기실 화면이 먼저 열린 뒤에 실패하면 방 없이 대기실에 갇힌다.
            if (SceneManager.GetActiveScene().name != SceneFlow.Lobby)
            {
                _lostReason = RoomLostReason.Disconnected;
                SceneFlow.LoadLocal(SceneFlow.Lobby);
            }
            return result;
        }
        finally
        {
            IsBusy = false;
        }
    }

    // 미리 로그인하는 중에 버튼을 누르면 새로 하지 않고 하던 것을 기다린다. 동시에 두 번 하면 예외가 난다.
    private static Task SignInAsync()
    {
        if (_signInTask == null || _signInTask.IsCompleted) _signInTask = PlayerAccount.SignInAsync();
        return _signInTask;
    }

    private static Task CloseSessionAsync(ISession session) =>
        session.IsHost ? session.AsHost().DeleteAsync() : session.LeaveAsync();

    private static async Task<bool> SetInGameAsync(bool isInGame)
    {
        if (IsBusy) return false;

        IsBusy = true;
        IHostSession session = _session.AsHost();
        try
        {
            SetInGame(session, isInGame);
            await session.SavePropertiesAsync();
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"방 상태 변경 실패: {exception}");
            // 서버에 저장되지 않았으므로 내 PC의 값도 되돌린다.
            SetInGame(session, !isInGame);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static void SetInGame(IHostSession session, bool isInGame)
    {
        session.IsLocked = isInGame;
        session.SetProperty(InGameKey, MakeFlag(isInGame));
    }

    private static void SetSettings(IHostSession session, RoomSettings settings)
    {
        session.Name = MakeTitle(settings.Title);
        session.SetProperty(MapKey, new SessionProperty(settings.MapNumber.ToString()));
        session.SetProperty(ModeKey, new SessionProperty(((int)settings.Mode).ToString()));
        session.SetProperty(ItemsKey, MakeFlag(settings.HasItems));
    }

    private static RoomResult ToResult(Exception exception)
    {
        if (exception is not SessionException sessionException) return RoomResult.ConnectionFailed;
        if (sessionException.Error == SessionError.SessionNotFound) return RoomResult.CodeNotFound;

        string message = sessionException.Message;
        if (message.Contains(FullMessage)) return RoomResult.Full;
        if (message.Contains(LockedMessage)) return RoomResult.InGame;
        if (message.Contains(InvalidCharacterMessage) || message.Contains(InvalidCodeMessage)) return RoomResult.CodeNotFound;
        return RoomResult.ConnectionFailed;
    }

    private static void SetSession(ISession session)
    {
        if (_session != null) _session.Changed -= NotifyChanged;
        _session = session;
        if (_session != null) _session.Changed += NotifyChanged;
        NotifyChanged();
    }

    private static void NotifyChanged() => OnRoomChanged?.Invoke();

    private static string MakeTitle(string input)
    {
        string title = input.Trim();
        if (title.Length == 0) title = PlayerAccount.Nickname;
        return title.Length <= RoomSettings.MaxTitleLength ? title : title[..RoomSettings.MaxTitleLength];
    }

    private static SessionProperty MakeFlag(bool value) => new(value ? "1" : "0");

    private static bool ReadFlag(IReadOnlyDictionary<string, SessionProperty> properties, string key) =>
        properties[key].Value == "1";

    private static RoomSettings ReadSettings(string title, IReadOnlyDictionary<string, SessionProperty> properties) => new(
        title,
        int.Parse(properties[MapKey].Value),
        (RoomMode)int.Parse(properties[ModeKey].Value),
        ReadFlag(properties, ItemsKey));
}
