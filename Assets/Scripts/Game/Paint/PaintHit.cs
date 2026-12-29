using UnityEngine;

/// <summary>
/// 페인트가 한 번 부딪힌 정보. 멀티플레이에서는 이 값만 보내면 모든 PC에서 같은 큰 얼룩이 나온다.
/// </summary>
public readonly struct PaintHit
{
    /// <summary>부딪힌 위치 (월드, m)</summary>
    public readonly Vector3 Position;

    /// <summary>표면이 바라보는 방향 (길이 1)</summary>
    public readonly Vector3 Normal;

    /// <summary>부딪힐 때의 방향과 속도 (m/s)</summary>
    public readonly Vector3 Velocity;

    /// <summary>덩어리 반지름 (m)</summary>
    public readonly float Size;

    /// <summary>페인트 색</summary>
    public readonly Color Color;

    /// <summary>플레이어 번호 (1~4). 0이면 주인 없음</summary>
    public readonly byte PlayerNumber;

    /// <summary>모양을 정하는 값. 같으면 모양도 같다</summary>
    public readonly int Seed;

    /// <summary>칠할 수 있는 표면에 맞았는지</summary>
    public readonly bool IsPaintable;

    public PaintHit(Vector3 position, Vector3 normal, Vector3 velocity, float size, Color color, byte playerNumber, int seed, bool isPaintable)
    {
        Position = position;
        Normal = normal;
        Velocity = velocity;
        Size = size;
        Color = color;
        PlayerNumber = playerNumber;
        Seed = seed;
        IsPaintable = isPaintable;
    }
}
