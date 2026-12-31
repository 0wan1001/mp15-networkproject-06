using System.Threading.Tasks;
using Firebase.Database;

/// <summary>귓속말을 받을 사람이 지금 있는 곳</summary>
public enum UserPlace
{
    /// <summary>접속해 있지 않다</summary>
    None,

    Lobby,
    Room,
    Game,
}

/// <summary>
/// 내가 대기실에 있는지 게임 중인지 Firebase에 적어 둔다. 로비에 있는 것은 LobbyPresence가 적는다.
/// 귓속말을 보내기 전에 받는 사람이 어디 있는지 이것으로 확인한다. RoomChat이 켜고 끈다.
/// </summary>
public static class RoomPresence
{
    // roomUsers/(계정 ID) = 아래 두 값 중 하나. 바꾸면 Firebase 규칙도 같이 바꾼다
    private const string UsersPath = "roomUsers";
    private const string RoomValue = "room";
    private const string GameValue = "game";

    private static readonly PresenceRecord Record = new(UsersPath);

    /// <summary>대기실에 있거나 게임 중이라고 적는다. 처음에는 PlayerAccount.SendAsync 안에서 부른다.</summary>
    public static void Write(bool isInGame) => Record.Write(isInGame ? GameValue : RoomValue);

    /// <summary>방에 없다고 적는다. 방을 나갈 때 부른다.</summary>
    public static void Remove() => Record.Remove();

    /// <summary>그 사람이 지금 어디 있는지 읽는다. PlayerAccount.SendAsync 안에서 부른다.</summary>
    public static async Task<UserPlace> FindPlaceAsync(string userId)
    {
        if (await LobbyPresence.IsInLobbyAsync(userId)) return UserPlace.Lobby;

        DataSnapshot place = await FirebaseDatabase.DefaultInstance.GetReference($"{UsersPath}/{userId}").GetValueAsync();
        return (place.Value as string) switch
        {
            RoomValue => UserPlace.Room,
            GameValue => UserPlace.Game,
            _ => UserPlace.None,
        };
    }
}
