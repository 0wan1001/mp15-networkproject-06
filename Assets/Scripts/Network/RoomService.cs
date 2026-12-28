using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Multiplayer;
using UnityEngine;

/// <summary>방 만들기, 입장의 결과. Ignored는 다른 일을 처리하는 중이거나 이미 방에 있어서 아무것도 하지 않았다는 뜻이다.</summary>
public enum RoomResult
{
    Success,
    Ignored,
    Full,
    InGame,
    CodeNotFound,
    ConnectionFailed,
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

    private static ISession _session;

    /// <summary>방 정보를 읽을 수 있게 되었을 때와 바뀌었을 때</summary>
    public static event Action OnRoomChanged;

    /// <summary>만들기, 입장, 나가기, 입장 막기를 처리하는 중인지. 그동안 버튼을 잠근다.</summary>
    public static bool IsBusy { get; private set; }

    /// <summary>방에 들어와 있는지. 참가자는 대기실 화면이 먼저 열리고 조금 뒤에 true가 될 수 있다.</summary>
    public static bool IsInRoom => _session != null;

    /// <summary>방 코드. 방에 있을 때만 읽는다.</summary>
    public static string Code => _session.Code;

    /// <summary>게임 중인지. 방에 있을 때만 읽는다.</summary>
    public static bool IsInGame => ReadFlag(InGameKey);

    /// <summary>제목, 맵, 모드, 아이템 여부. 방에 있을 때만 읽는다.</summary>
    public static RoomSettings Settings => new(
        _session.Name,
        int.Parse(_session.Properties[MapKey].Value),
        (RoomMode)int.Parse(_session.Properties[ModeKey].Value),
        ReadFlag(ItemsKey));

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
        }.WithRelayNetwork();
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

    /// <summary>방에서 나가 로비로 간다. 방장이면 방을 없앤다.</summary>
    public static async Task LeaveAsync()
    {
        if (IsBusy || !IsInRoom) return;

        IsBusy = true;
        ISession session = _session;
        SetSession(null);
        try
        {
            if (session.IsHost) await session.AsHost().DeleteAsync();
            else await session.LeaveAsync();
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

    /// <summary>방을 "게임 중"으로 바꾸고 새 입장을 막는다. 방장이 게임을 시작하기 전에 부른다. 실패하면 false다.</summary>
    public static Task<bool> CloseEntryAsync() => SetInGameAsync(true);

    /// <summary>방을 "대기 중"으로 바꾸고 입장을 다시 연다. 방장이 대기실로 돌아온 뒤에 부른다. 실패하면 false다.</summary>
    public static Task<bool> OpenEntryAsync() => SetInGameAsync(false);

    /// <summary>실패 이유를 화면에 보여 줄 문구로 바꾼다.</summary>
    public static string GetMessage(RoomResult result) => result switch
    {
        RoomResult.Full => "방이 가득 찼습니다",
        RoomResult.InGame => "이미 게임 중인 방입니다",
        RoomResult.CodeNotFound => "코드에 맞는 방이 없습니다",
        RoomResult.ConnectionFailed => "서버에 연결하지 못했습니다",
        _ => string.Empty,
    };

    private static async Task<RoomResult> EnterAsync(Func<Task> enter)
    {
        // 버튼을 연달아 눌러도 방이 하나만 생기게 한다.
        if (IsBusy || IsInRoom) return RoomResult.Ignored;

        IsBusy = true;
        try
        {
            await PlayerAccount.SignInAsync();
            await enter();
            return RoomResult.Success;
        }
        catch (Exception exception)
        {
            RoomResult result = ToResult(exception);
            if (result == RoomResult.ConnectionFailed) Debug.LogWarning($"방 접속 실패: {exception}");
            return result;
        }
        finally
        {
            IsBusy = false;
        }
    }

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

    private static bool ReadFlag(string key) => _session.Properties[key].Value == "1";
}
