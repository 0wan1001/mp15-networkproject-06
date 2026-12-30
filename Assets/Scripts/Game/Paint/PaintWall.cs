using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 맵의 벽과 장애물을 칠할 수 있게 만든다. 충돌 모양은 보이지 않고 보이는 모양은 외부 에셋이라 두 번째 UV가 없다.
/// 그래서 충돌 모양과 같은 판을 만들어 거기에 칠하고, 그 칠을 보이는 모양 위에 비춘다.
/// </summary>
public static class PaintWall
{
    private const float MaxHeight = 4f; // m. 바닥에서 이 높이까지만 칠한다. 총알은 가슴 높이로 날아간다
    private const float Gap = 0.2f; // m. 텍스처에서 면 사이를 띄우는 폭
    private const float Reach = 0.6f; // m. 충돌 모양에서 이만큼 떨어진 보이는 모양까지 칠을 비춘다
    private const int RingSteps = 96; // 개. 둥근 것을 둘러 가며 나누는 수
    private const float RingRow = 0.5f; // m. 둥근 것을 위아래로 나누는 높이

    /// <summary>충돌체 하나를 칠할 수 있게 만든다. 플레이어가 닿을 수 없는 쪽만 있으면 null이다. 만든 것은 PaintManager.Register에 넘긴다.</summary>
    public static PaintSurface Create(Collider collider, Bounds floor, IReadOnlyList<MeshRenderer> renderers)
    {
        PaintProjection projection = collider is BoxCollider box ? CreateBox(box, floor) : CreateRing(collider, floor);
        if (projection == null) return null;

        Bounds reach = collider.bounds;
        reach.Expand(Reach * 2f);
        foreach (MeshRenderer renderer in renderers)
        {
            if (renderer.bounds.Intersects(reach)) projection.Add(renderer);
        }

        // PaintSurface가 MeshFilter를 함께 붙인다. MeshRenderer가 없어서 이 판은 보이지 않는다.
        PaintSurface surface = collider.gameObject.AddComponent<PaintSurface>();
        surface.SetProjection(projection);
        return surface;
    }

    // 상자의 옆면 4개와 윗면을 텍스처에 한 줄씩 쌓는다. 바닥 쪽을 보지 않는 면은 뺀다.
    private static PaintProjection CreateBox(BoxCollider box, Bounds floor)
    {
        Transform transform = box.transform;
        Vector3 half = box.size * 0.5f;
        Vector3 min = box.center - half;
        Vector3 max = box.center + half;
        // 맵의 상자는 옆으로만 돌아가 있어서 높이는 그대로 잴 수 있다.
        float ground = transform.InverseTransformPoint(new Vector3(transform.position.x, floor.max.y, transform.position.z)).y;
        min.y = Mathf.Max(min.y, ground);
        bool hasTop = max.y <= ground + MaxHeight;
        max.y = Mathf.Min(max.y, ground + MaxHeight);
        if (max.y <= min.y) return null;

        var faces = new List<BoxFace>
        {
            new(0, Vector3.right, new Vector3(max.x, min.y, min.z), Vector3.forward * (max.z - min.z), Vector3.up * (max.y - min.y)),
            new(1, Vector3.left, new Vector3(min.x, min.y, min.z), Vector3.forward * (max.z - min.z), Vector3.up * (max.y - min.y)),
            new(2, Vector3.forward, new Vector3(min.x, min.y, max.z), Vector3.right * (max.x - min.x), Vector3.up * (max.y - min.y)),
            new(3, Vector3.back, new Vector3(min.x, min.y, min.z), Vector3.right * (max.x - min.x), Vector3.up * (max.y - min.y)),
        };
        if (hasTop) faces.Add(new BoxFace(4, Vector3.up, new Vector3(min.x, max.y, min.z), Vector3.right * (max.x - min.x), Vector3.forward * (max.z - min.z)));
        faces.RemoveAll(face => !IsOverFloor(face, transform, floor));
        if (faces.Count == 0) return null;

        float width = 0f;
        float height = 0f;
        foreach (BoxFace face in faces)
        {
            width = Mathf.Max(width, face.Right.magnitude);
            height += face.Up.magnitude + Gap;
        }

        var projection = new PaintProjection(min, max, Reach, Mathf.Max(width, height), false);
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        float bottom = Gap * 0.5f;
        foreach (BoxFace face in faces)
        {
            var rect = new Vector4(0f, bottom / height, face.Right.magnitude / width, face.Up.magnitude / height);
            projection.SetFace(face.Index, rect);
            bottom += face.Up.magnitude + Gap;

            int first = vertices.Count;
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector2(i & 1, i >> 1);
                vertices.Add(face.Corner + face.Right * corner.x + face.Up * corner.y);
                normals.Add(face.Normal);
                uvs.Add(new Vector2(rect.x + rect.z * corner.x, rect.y + rect.w * corner.y));
            }
            AddQuad(triangles, first, first + 1, first + 2, first + 3, Vector3.Dot(Vector3.Cross(face.Up, face.Right), face.Normal) > 0f);
        }
        projection.SetMesh(vertices, normals, uvs, triangles);
        return projection;
    }

    // 기둥과 언덕은 둘레를 따라 펼친다. 밖에서 가운데로 광선을 쏘아 겉모양을 잰다.
    private static PaintProjection CreateRing(Collider collider, Bounds floor)
    {
        Transform transform = collider.transform;
        Bounds bounds = collider.bounds;
        float bottom = Mathf.Max(bounds.min.y, floor.max.y);
        float top = Mathf.Min(bounds.max.y, floor.max.y + MaxHeight);
        if (top <= bottom) return null;

        int rows = Mathf.Max(1, Mathf.CeilToInt((top - bottom) / RingRow));
        float far = bounds.extents.magnitude + 1f;
        Vector3 center = transform.InverseTransformPoint(new Vector3(bounds.center.x, bottom, bounds.center.z));
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        float perimeter = 0f;
        float radius = 0f;
        for (int row = 0; row <= rows; row++)
        for (int step = 0; step <= RingSteps; step++)
        {
            // 셰이더의 atan2(x, z)와 같은 순서로 -180도부터 돈다.
            float angle = (step / (float)RingSteps - 0.5f) * 360f;
            Vector3 outward = transform.rotation * (Quaternion.Euler(0f, angle, 0f) * Vector3.forward);
            // 맨 위와 맨 아래는 모서리라 광선이 빗나가지 않게 조금 안쪽에서 잰다.
            float y = Mathf.Lerp(bottom, top, row / (float)rows);
            var axis = new Vector3(bounds.center.x, Mathf.Clamp(y, bottom + 0.02f, top - 0.02f), bounds.center.z);
            Vector3 point = row > 0 ? transform.TransformPoint(vertices[vertices.Count - RingSteps - 1]) : axis;
            Vector3 normal = outward;
            if (collider.Raycast(new Ray(axis + outward * far, -outward), out RaycastHit hit, far))
            {
                point = hit.point;
                normal = hit.normal;
            }
            point.y = y;
            vertices.Add(transform.InverseTransformPoint(point));
            normals.Add(transform.InverseTransformDirection(normal));
            uvs.Add(new Vector2(step / (float)RingSteps, row / (float)rows));
            if (row == 0 && step > 0) perimeter += Vector3.Distance(vertices[step], vertices[step - 1]);
            radius = Mathf.Max(radius, Vector2.Distance(new Vector2(point.x, point.z), new Vector2(axis.x, axis.z)));
            if (row == 0 || step == 0) continue;

            int last = vertices.Count - 1;
            AddQuad(triangles, last - RingSteps - 2, last - RingSteps - 1, last - 1, last, true);
        }

        float height = top - bottom;
        var projection = new PaintProjection(center, center + new Vector3(radius, height, 0f), Reach, Mathf.Max(perimeter, height), true);
        projection.SetMesh(vertices, normals, uvs, triangles);
        return projection;
    }

    // 면 바로 앞이 맵 안인지. 맵 가장자리 벽의 바깥쪽처럼 아무도 볼 수 없는 면을 거른다.
    private static bool IsOverFloor(in BoxFace face, Transform transform, Bounds floor)
    {
        Vector3 front = transform.TransformPoint(face.Corner + (face.Right + face.Up) * 0.5f + face.Normal * 0.3f);
        return front.x > floor.min.x && front.x < floor.max.x && front.z > floor.min.z && front.z < floor.max.z;
    }

    // a, b는 아래 왼쪽과 오른쪽, c, d는 위 왼쪽과 오른쪽이다.
    private static void AddQuad(List<int> triangles, int a, int b, int c, int d, bool isClockwise)
    {
        if (isClockwise) triangles.AddRange(new[] { a, c, b, b, c, d });
        else triangles.AddRange(new[] { a, b, c, b, d, c });
    }

    private readonly struct BoxFace
    {
        public readonly int Index; // PaintSurface.shader의 면 번호
        public readonly Vector3 Normal;
        public readonly Vector3 Corner;
        public readonly Vector3 Right;
        public readonly Vector3 Up;

        public BoxFace(int index, Vector3 normal, Vector3 corner, Vector3 right, Vector3 up)
        {
            Index = index;
            Normal = normal;
            Corner = corner;
            Right = right;
            Up = up;
        }
    }
}
