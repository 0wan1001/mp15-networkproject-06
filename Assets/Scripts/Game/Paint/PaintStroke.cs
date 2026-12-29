using UnityEngine;

/// <summary>
/// 표면에 칠하는 모양 하나. 터진 얼룩이거나, 흐르는 줄기의 한 토막이다.
/// GetDistance의 식은 PaintShape.hlsl과 같아야 화면과 판정이 맞는다.
/// </summary>
public struct PaintStroke
{
    /// <summary>얼룩의 가운데, 또는 줄기 토막의 시작 (월드, m)</summary>
    public Vector3 Center;

    /// <summary>표면이 바라보는 방향</summary>
    public Vector3 Normal;

    /// <summary>얼룩이 길어지는 방향</summary>
    public Vector3 Forward;

    /// <summary>줄기 토막의 끝 (월드, m). 줄기일 때만 쓴다</summary>
    public Vector3 End;

    /// <summary>반지름 (m)</summary>
    public float Radius;

    /// <summary>앞뒤로 길어지는 배율 (1 이상)</summary>
    public float Stretch;

    /// <summary>퍼진 정도 (0~1)</summary>
    public float Growth;

    public float EdgeNoise;
    public float FingerLength;
    public float FingerCount;

    /// <summary>모양을 정하는 값 (0~1)</summary>
    public float Seed;

    public bool IsLine;
    public Color Color;
    public byte PlayerNumber;

    /// <summary>칠이 닿을 수 있는 가장 먼 거리 (m)</summary>
    public readonly float Reach => IsLine
        ? Radius + Vector3.Distance(Center, End) * 0.5f
        : Radius * Stretch * (1f + EdgeNoise * 0.4f + FingerLength);

    /// <summary>칠이 닿을 수 있는 영역</summary>
    public readonly Bounds Bounds => new(IsLine ? (Center + End) * 0.5f : Center, Vector3.one * (Reach * 2f + 0.1f));

    /// <summary>외곽선까지의 거리 (m). 0보다 크면 안쪽이라 칠해진다.</summary>
    public readonly float GetDistance(Vector3 position, Vector3 surfaceNormal)
    {
        // 얇은 벽의 반대편에는 칠하지 않는다.
        if (Vector3.Dot(surfaceNormal, Normal) < -0.1f) return -1f;

        // 바닥에 터진 페인트가 옆에 선 벽의 뒷면까지 칠하지 않는다. 모서리 아래로 넘어가는 칠은 그대로 둔다.
        Vector3 offset = position - Center;
        float height = Vector3.Dot(offset, Normal);
        if (height > 0.02f && Vector3.Dot(offset, surfaceNormal) > 0.02f) return -1f;

        if (IsLine)
        {
            Vector3 line = End - Center;
            float along = Mathf.Clamp01(Vector3.Dot(position - Center, line) / Mathf.Max(line.sqrMagnitude, 1e-6f));
            return Radius - Vector3.Distance(position, Center + line * along);
        }

        if (height < -0.5f * Radius) return -1f;

        float z = Vector3.Dot(offset, Forward) / Stretch;
        float x = Vector3.Dot(offset, Vector3.Cross(Normal, Forward)) * Mathf.Sqrt(Stretch);
        float distance = Mathf.Sqrt(x * x + z * z + height * height) / Radius;
        return (GetOutline(Mathf.Atan2(x, z)) - distance) * Radius;
    }

    /// <summary>가운데에서 angle 쪽 외곽선까지의 벡터 (월드, m). 0이면 Forward 쪽이다.</summary>
    public readonly Vector3 GetOutlineOffset(float angle)
    {
        float distance = GetOutline(angle) * Radius;
        return Vector3.Cross(Normal, Forward) * (Mathf.Sin(angle) * distance / Mathf.Sqrt(Stretch))
            + Forward * (Mathf.Cos(angle) * distance * Stretch);
    }

    // 각도에 따른 외곽선 (반지름의 배율). PaintShape.hlsl의 PaintOutline과 같다.
    private readonly float GetOutline(float angle)
    {
        float noise = 0.17f * Mathf.Sin(2f * angle + Phase(13.7f)) + 0.13f * Mathf.Sin(3f * angle + Phase(29.3f))
            + 0.08f * Mathf.Sin(5f * angle + Phase(47.9f));
        float lobe = 0.5f + 0.5f * Mathf.Cos(FingerCount * angle + Phase(71.1f) + 1.3f * Mathf.Sin(2f * angle + Phase(97.3f)));
        lobe = Mathf.Clamp01((lobe - 0.3f) / 0.7f);
        lobe = lobe * lobe * (3f - 2f * lobe);
        float finger = lobe * (0.45f + 0.55f * Mathf.Sin(3f * angle + Phase(113.9f)));
        return Growth * (0.86f + EdgeNoise * noise + FingerLength * Growth * Mathf.Max(finger, 0f));
    }

    private readonly float Phase(float scale) => Mathf.Repeat(Seed * scale, 1f) * 2f * Mathf.PI;
}
