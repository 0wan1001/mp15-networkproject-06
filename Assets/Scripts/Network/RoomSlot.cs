using System;
using Unity.Collections;
using Unity.Netcode;

/// <summary>캐릭터 종류. 네트워크로 보내므로 값을 바꾸지 않는다.</summary>
public enum CharacterType : byte
{
    None = 0,
    Blaze = 1,
    DrSplash = 2,
    Hex = 3,
    Glitch = 4,
}

/// <summary>대기실 한 칸의 정보. 호스트의 RoomSlots가 채우고, 모든 PC가 같은 값을 읽는다.</summary>
public struct RoomSlot : INetworkSerializable, IEquatable<RoomSlot>
{
    /// <summary>플레이어 번호 (1~4)</summary>
    public int Number;

    public FixedString64Bytes Nickname;

    /// <summary>계정 ID. 프로필과 전적을 읽을 때 쓴다. 로그인하지 않았으면 빈 글자다.</summary>
    public FixedString64Bytes UserId;

    /// <summary>고른 캐릭터. 아직 안 골랐으면 None이다.</summary>
    public CharacterType Character;

    /// <summary>팀 번호 (1~2). 개인전이면 0이다.</summary>
    public int Team;

    /// <summary>색 번호 (0부터). 실제 색은 RoomSlots.GetColor로 읽는다.</summary>
    public int ColorIndex;

    public bool IsReady;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Number);
        serializer.SerializeValue(ref Nickname);
        serializer.SerializeValue(ref UserId);
        serializer.SerializeValue(ref Character);
        serializer.SerializeValue(ref Team);
        serializer.SerializeValue(ref ColorIndex);
        serializer.SerializeValue(ref IsReady);
    }

    public bool Equals(RoomSlot other) =>
        Number == other.Number && Nickname.Equals(other.Nickname) && UserId.Equals(other.UserId)
        && Character == other.Character && Team == other.Team && ColorIndex == other.ColorIndex && IsReady == other.IsReady;
}
