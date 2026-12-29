using UnityEngine;

/// <summary>
/// 씨앗이 같으면 어느 PC에서나 같은 순서로 나오는 난수. UnityEngine.Random은 다른 코드와 순서가 섞여서 쓰지 않는다.
/// </summary>
public struct PaintRandom
{
    private uint _state;

    public PaintRandom(int seed) => _state = (uint)seed * 2654435761u ^ 0x9E3779B9u | 1u;

    /// <summary>min 이상 max 미만의 값</summary>
    public float Range(float min, float max)
    {
        _state ^= _state << 13;
        _state ^= _state >> 17;
        _state ^= _state << 5;
        return min + (max - min) * ((_state >> 8) / 16777216f);
    }

    /// <summary>다른 것에 물려줄 새 씨앗</summary>
    public int NextSeed() => (int)Range(1f, 16000000f);

    /// <summary>normal에 수직인 아무 방향 (길이 1)</summary>
    public Vector3 OnPlane(Vector3 normal)
    {
        Vector3 axis = Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up;
        return Quaternion.AngleAxis(Range(0f, 360f), normal) * Vector3.ProjectOnPlane(axis, normal).normalized;
    }
}
