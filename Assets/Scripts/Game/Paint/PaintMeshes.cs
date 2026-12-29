using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 액체를 그릴 때 돌려 쓰는 메시를 만든다. 만든 메시는 PaintManager가 끝날 때 지운다.
/// </summary>
public static class PaintMeshes
{
    /// <summary>반지름 1인 공. 덩어리와 방울에 쓴다.</summary>
    public static Mesh CreateBall(int segments, int rings)
    {
        var vertices = new List<Vector3>();
        for (int y = 0; y <= rings; y++)
        {
            float down = Mathf.PI * y / rings;
            for (int x = 0; x <= segments; x++)
            {
                float turn = 2f * Mathf.PI * x / segments;
                vertices.Add(new Vector3(Mathf.Sin(down) * Mathf.Cos(turn), Mathf.Sin(down) * Mathf.Sin(turn), Mathf.Cos(down)));
            }
        }
        var mesh = new Mesh { name = "PaintBall" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(CreateGridTriangles(segments, rings), 0);
        return mesh;
    }

    /// <summary>물튀김용 격자. 모양은 셰이더가 만들고, 여기서는 자리 번호(uv)만 넣는다.</summary>
    public static Mesh CreateSplash(int segments, int rings)
    {
        var positions = new List<Vector3>();
        var uvs = new List<Vector2>();
        for (int y = 0; y <= rings; y++)
        {
            for (int x = 0; x <= segments; x++)
            {
                positions.Add(Vector3.zero);
                uvs.Add(new Vector2((float)x / segments, (float)y / rings));
            }
        }
        var mesh = new Mesh { name = "PaintSplash", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(positions);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(CreateGridTriangles(segments, rings), 0);
        return mesh;
    }

    private static List<int> CreateGridTriangles(int segments, int rings)
    {
        var triangles = new List<int>();
        for (int y = 0; y < rings; y++)
        {
            for (int x = 0; x < segments; x++)
            {
                int start = y * (segments + 1) + x;
                int below = start + segments + 1;
                triangles.AddRange(new[] { start, below, start + 1, start + 1, below, below + 1 });
            }
        }
        return triangles;
    }
}
