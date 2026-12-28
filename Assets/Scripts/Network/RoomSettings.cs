/// <summary>방 모드. 세션에 숫자로 저장하므로 값을 바꾸지 않는다.</summary>
public enum RoomMode
{
    Solo = 0,
    Team = 1,
}

/// <summary>
/// 방 제목, 맵, 모드, 아이템 여부. 방을 만들 때 넘기고, 들어간 뒤에는 RoomService.Settings로 읽는다.
/// </summary>
public readonly struct RoomSettings
{
    /// <summary>제목 최대 글자 수 (자)</summary>
    public const int MaxTitleLength = 10;

    private static readonly string[] MapNames = { "놀이공원", "채굴장", "페인트공장" };

    public RoomSettings(string title, int mapNumber, RoomMode mode, bool hasItems)
    {
        Title = title;
        MapNumber = mapNumber;
        Mode = mode;
        HasItems = hasItems;
    }

    /// <summary>맵 개수 (개)</summary>
    public static int MapCount => MapNames.Length;

    /// <summary>방 제목. 만들 때 비워 두면 방장 닉네임이 된다.</summary>
    public string Title { get; }

    /// <summary>맵 번호 (1~MapCount). 맵 명세의 번호와 같다.</summary>
    public int MapNumber { get; }

    /// <summary>개인전 또는 팀전</summary>
    public RoomMode Mode { get; }

    /// <summary>true면 아이템전, false면 노템전</summary>
    public bool HasItems { get; }

    /// <summary>맵 번호로 이름을 찾는다.</summary>
    public static string GetMapName(int mapNumber) => MapNames[mapNumber - 1];
}
