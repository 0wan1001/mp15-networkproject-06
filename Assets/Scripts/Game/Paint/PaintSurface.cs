using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 칠할 수 있는 표면. 바닥, 벽, 경사면처럼 움직이지 않는 메시에 붙인다. 이 컴포넌트가 없으면 칠해지지 않는다.
/// 메시에는 겹치지 않는 두 번째 UV(모델 설정의 Generate Lightmap UVs)와 Read/Write가 필요하다.
/// 맵의 벽과 장애물은 PaintWall이 게임 중에 붙인다.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(Collider))]
public class PaintSurface : MonoBehaviour
{
    private const int MaxStrokesPerDraw = 48; // PaintStamp.shader와 같아야 한다
    private const float CellSize = 0.25f; // m. 판정 칸 크기. 08-페인트-명세.md
    private const float MaxCellEdge = 0.36f; // m. 칸으로 나눈 삼각형의 가장 긴 변. 0.25m 칸의 대각선 길이다
    private const float ChunkSize = 2f; // m. 칸을 빨리 찾기 위해 묶는 크기
    private const float UvFill = 0.6f; // 펼친 UV가 텍스처를 채우는 비율 어림값

    private static readonly int PaintId = Shader.PropertyToID("_Paint");
    private static readonly int PreviousId = Shader.PropertyToID("_Previous");
    private static readonly int MatrixId = Shader.PropertyToID("_SurfaceToWorld");
    private static readonly int RectId = Shader.PropertyToID("_StampRect");
    private static readonly int CountId = Shader.PropertyToID("_StrokeCount");
    private static readonly int AId = Shader.PropertyToID("_StrokeA");
    private static readonly int BId = Shader.PropertyToID("_StrokeB");
    private static readonly int CId = Shader.PropertyToID("_StrokeC");
    private static readonly int DId = Shader.PropertyToID("_StrokeD");
    private static readonly int ColorId = Shader.PropertyToID("_StrokeColor");

    // 표면을 그릴 때 잠깐 쓰는 배열. 모든 표면이 같이 쓴다.
    private static readonly Vector4[] A = new Vector4[MaxStrokesPerDraw];
    private static readonly Vector4[] B = new Vector4[MaxStrokesPerDraw];
    private static readonly Vector4[] C = new Vector4[MaxStrokesPerDraw];
    private static readonly Vector4[] D = new Vector4[MaxStrokesPerDraw];
    private static readonly Vector4[] Colors = new Vector4[MaxStrokesPerDraw];

    private readonly List<PaintStroke> _strokes = new();
    private readonly Dictionary<Vector3Int, List<int>> _chunks = new();
    private readonly Dictionary<Vector3Int, Vector4> _chunkUvs = new(); // 묶음이 텍스처에서 차지하는 범위 (0~1. 왼쪽, 아래, 오른쪽, 위)
    private Cell[] _cells = System.Array.Empty<Cell>();
    private Mesh _mesh;
    private RenderTexture _texture;
    private int _textureSize;
    private MaterialPropertyBlock _properties;
    private RenderParams _renderParams;
    private PaintProjection _projection; // 칠을 다른 모양 위에 비출 때만 있다

    /// <summary>표면이 있는 영역 (월드)</summary>
    public Bounds Bounds { get; private set; }

    /// <summary>칠 텍스처 크기 (픽셀). 아직 안 칠했으면 0</summary>
    public int TextureSize => _texture != null ? _textureSize : 0;

    /// <summary>판정 칸 수</summary>
    public int CellCount => _cells.Length;

    /// <summary>칠을 보이는 모양 위에 비추게 한다. PaintWall이 Register 전에 부른다.</summary>
    public void SetProjection(PaintProjection projection)
    {
        _projection = projection;
        GetComponent<MeshFilter>().sharedMesh = projection.Mesh;
    }

    /// <summary>준비한다. PaintManager가 시작할 때 부른다. 쓸 수 없는 메시면 false.</summary>
    public bool Initialize(PaintSettings.OptimizationSettings settings, Material material)
    {
        _mesh = GetComponent<MeshFilter>().sharedMesh;
        if (!_mesh.isReadable || !_mesh.HasVertexAttribute(VertexAttribute.TexCoord1))
        {
            Debug.LogWarning($"{name}: 메시에 두 번째 UV나 Read/Write가 없어서 칠할 수 없어요.", this);
            return false;
        }

        Bounds = GetComponent<Collider>().bounds;
        float area = CreateCells();
        // 벽은 긴 면을 한 줄에 펼쳐서 넓이가 아니라 길이로 정한다.
        float length = _projection != null ? _projection.Length : Mathf.Sqrt(area / UvFill);
        int size = Mathf.NextPowerOfTwo(Mathf.CeilToInt(length * settings.TexelsPerMeter));
        _textureSize = Mathf.Clamp(size, 64, settings.MaxTextureSize);
        _properties = new MaterialPropertyBlock();
        _renderParams = new RenderParams(material)
        {
            matProps = new MaterialPropertyBlock(),
            receiveShadows = true,
            layer = gameObject.layer,
        };
        if (_projection != null) _projection.SetProperties(_renderParams.matProps, transform);
        return true;
    }

    private void OnDestroy()
    {
        ReleaseTexture();
        if (_projection != null) Destroy(_projection.Mesh);
    }

    /// <summary>이번 프레임에 칠할 모양을 넣는다.</summary>
    public void AddStroke(in PaintStroke stroke) => _strokes.Add(stroke);

    /// <summary>모아 둔 모양을 텍스처에 칠한다. spares는 같은 크기 텍스처를 돌려 쓰는 곳이다.</summary>
    public void Flush(CommandBuffer commands, Material stampMaterial, Dictionary<int, RenderTexture> spares)
    {
        // 그래픽 장치가 초기화되면 텍스처 내용이 사라진다.
        if (_texture != null && !_texture.IsCreated()) RestoreFromCells();
        if (_strokes.Count == 0) return;
        if (_texture == null) CreatePaintTexture(commands, stampMaterial);

        for (int start = 0; start < _strokes.Count; start += MaxStrokesPerDraw)
        {
            int count = Mathf.Min(MaxStrokesPerDraw, _strokes.Count - start);
            Vector2 min = Vector2.one;
            Vector2 max = Vector2.zero;
            for (int i = 0; i < count; i++)
            {
                Pack(_strokes[start + i], i);
                ExpandUvRange(_strokes[start + i].Bounds, ref min, ref max);
            }
            int left = Mathf.Clamp(Mathf.FloorToInt(min.x * _textureSize) - 2, 0, _textureSize);
            int bottom = Mathf.Clamp(Mathf.FloorToInt(min.y * _textureSize) - 2, 0, _textureSize);
            int right = Mathf.Clamp(Mathf.CeilToInt(max.x * _textureSize) + 2, 0, _textureSize);
            int top = Mathf.Clamp(Mathf.CeilToInt(max.y * _textureSize) + 2, 0, _textureSize);
            if (right <= left || top <= bottom) continue; // 표면에 닿지 않았다

            // 읽으면서 쓸 수 없어서 옆 텍스처에 복사해 두고 읽는다. 칠이 닿는 네모만 복사하고 고쳐서 큰 바닥도 가볍다.
            if (!spares.TryGetValue(_textureSize, out RenderTexture previous))
            {
                previous = CreateTexture(_textureSize);
                spares[_textureSize] = previous;
            }
            _properties.SetTexture(PreviousId, previous);
            _properties.SetVector(RectId, new Vector4(left, bottom, right, top));
            _properties.SetMatrix(MatrixId, transform.localToWorldMatrix);
            _properties.SetInt(CountId, count);
            _properties.SetVectorArray(AId, A);
            _properties.SetVectorArray(BId, B);
            _properties.SetVectorArray(CId, C);
            _properties.SetVectorArray(DId, D);
            _properties.SetVectorArray(ColorId, Colors);

            commands.Clear();
            commands.CopyTexture(_texture, 0, 0, left, bottom, right - left, top - bottom, previous, 0, 0, left, bottom);
            DrawStamp(commands, stampMaterial);
        }
        _strokes.Clear();
        _renderParams.matProps.SetTexture(PaintId, _texture);
    }

    // 표면이 없는 픽셀은 흰색에 두께 0으로 남겨, 테두리를 그릴 때 빈 바닥과 구분한다.
    private void CreatePaintTexture(CommandBuffer commands, Material stampMaterial)
    {
        _texture = CreateTexture(_textureSize);
        _properties.SetTexture(PreviousId, Texture2D.blackTexture);
        _properties.SetMatrix(MatrixId, transform.localToWorldMatrix);
        _properties.SetVector(RectId, new Vector4(0f, 0f, _textureSize, _textureSize));
        _properties.SetInt(CountId, 0);
        commands.Clear();
        DrawStamp(commands, stampMaterial);
    }

    private void DrawStamp(CommandBuffer commands, Material stampMaterial)
    {
        commands.SetRenderTarget(_texture);
        for (int submesh = 0; submesh < _mesh.subMeshCount; submesh++)
        {
            commands.DrawMesh(_mesh, Matrix4x4.identity, stampMaterial, submesh, 0, _properties);
        }
        Graphics.ExecuteCommandBuffer(commands);
    }

    /// <summary>칠해진 자국을 이번 프레임에 그린다.</summary>
    public void Draw()
    {
        if (_texture == null) return;
        if (_projection != null)
        {
            _projection.Draw(_renderParams);
            return;
        }
        for (int submesh = 0; submesh < _mesh.subMeshCount; submesh++)
        {
            Graphics.RenderMesh(_renderParams, _mesh, submesh, transform.localToWorldMatrix);
        }
    }

    /// <summary>모양 안에 있는 판정 칸의 주인을 바꾼다. 화면 그림과 같은 식을 쓴다.</summary>
    public void Claim(in PaintStroke stroke)
    {
        Bounds bounds = stroke.Bounds;
        Vector3Int min = GetChunk(bounds.min);
        Vector3Int max = GetChunk(bounds.max);
        for (int x = min.x; x <= max.x; x++)
        for (int y = min.y; y <= max.y; y++)
        for (int z = min.z; z <= max.z; z++)
        {
            if (!_chunks.TryGetValue(new Vector3Int(x, y, z), out List<int> chunk)) continue;
            foreach (int index in chunk)
            {
                ref Cell cell = ref _cells[index];
                if (stroke.GetDistance(cell.Position, cell.Normal) <= 0f) continue;
                cell.PlayerNumber = stroke.PlayerNumber;
                cell.Color = stroke.Color;
                cell.IsPainted = true;
            }
        }
    }

    /// <summary>가장 가까운 칸을 찾는다. 가까운 칸이 없으면 false. distance는 지금까지 찾은 가장 가까운 거리(m)다.</summary>
    public bool TryFindCell(Vector3 position, Vector3 normal, ref float distance, out Cell nearest)
    {
        nearest = default;
        bool found = false;
        Vector3 range = Vector3.one * distance;
        Vector3Int min = GetChunk(position - range);
        Vector3Int max = GetChunk(position + range);
        for (int x = min.x; x <= max.x; x++)
        for (int y = min.y; y <= max.y; y++)
        for (int z = min.z; z <= max.z; z++)
        {
            if (!_chunks.TryGetValue(new Vector3Int(x, y, z), out List<int> chunk)) continue;
            foreach (int index in chunk)
            {
                Cell cell = _cells[index];
                float cellDistance = Vector3.Distance(cell.Position, position);
                if (cellDistance >= distance || Vector3.Dot(cell.Normal, normal) < 0.5f) continue;
                distance = cellDistance;
                nearest = cell;
                found = true;
            }
        }
        return found;
    }

    /// <summary>플레이어마다 칠한 넓이(m²)를 areas[플레이어 번호]에 더한다. 안 칠한 넓이는 넣지 않고 전체 넓이를 돌려준다.</summary>
    public float AddAreas(float[] areas)
    {
        float total = 0f;
        foreach (Cell cell in _cells)
        {
            total += cell.Area;
            if (cell.IsPainted) areas[cell.PlayerNumber] += cell.Area;
        }
        return total;
    }

    /// <summary>칠과 판정을 모두 지운다.</summary>
    public void Clear()
    {
        _strokes.Clear();
        ReleaseTexture();
        for (int i = 0; i < _cells.Length; i++)
        {
            _cells[i].IsPainted = false;
            _cells[i].PlayerNumber = 0;
        }
    }

    // 영역에 걸친 칸 묶음들이 텍스처에서 차지하는 범위를 min, max에 더한다.
    private void ExpandUvRange(Bounds bounds, ref Vector2 min, ref Vector2 max)
    {
        bounds.Expand(CellSize * 2f); // 칸 사이에 떨어진 작은 방울도 옆 칸을 찾게 한다
        Vector3Int from = GetChunk(bounds.min);
        Vector3Int to = GetChunk(bounds.max);
        for (int x = from.x; x <= to.x; x++)
        for (int y = from.y; y <= to.y; y++)
        for (int z = from.z; z <= to.z; z++)
        {
            if (!_chunkUvs.TryGetValue(new Vector3Int(x, y, z), out Vector4 uv)) continue;
            min = Vector2.Min(min, new Vector2(uv.x, uv.y));
            max = Vector2.Max(max, new Vector2(uv.z, uv.w));
        }
    }

    // 판정 칸마다 작은 점을 칠해 그림을 되살린다. 원래보다 외곽선이 뭉툭하지만 색과 위치는 같다.
    private void RestoreFromCells()
    {
        ReleaseTexture();
        foreach (Cell cell in _cells)
        {
            if (!cell.IsPainted) continue;
            _strokes.Add(new PaintStroke
            {
                Center = cell.Position, End = cell.Position, Normal = cell.Normal, Radius = CellSize * 0.7f,
                IsLine = true, Color = cell.Color, PlayerNumber = cell.PlayerNumber,
            });
        }
    }

    // 표면을 판정 칸으로 나누고 전체 넓이(m²)를 돌려준다.
    private float CreateCells()
    {
        var cells = new List<Cell>();
        Vector3[] vertices = _mesh.vertices;
        Vector2[] uvs = _mesh.uv2;
        int[] triangles = _mesh.triangles;
        float total = 0f;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 a = transform.TransformPoint(vertices[triangles[i]]);
            Vector3 ab = transform.TransformPoint(vertices[triangles[i + 1]]) - a;
            Vector3 ac = transform.TransformPoint(vertices[triangles[i + 2]]) - a;
            Vector3 cross = Vector3.Cross(ab, ac);
            float area = cross.magnitude * 0.5f;
            if (area < 1e-6f) continue;
            total += area;

            Vector3 normal = cross.normalized;
            Split(a, a + ab, a + ac, uvs[triangles[i]], uvs[triangles[i + 1]], uvs[triangles[i + 2]], normal, cells);
        }
        _cells = cells.ToArray();
        return total;
    }

    // 삼각형을 가장 긴 변에서 반으로 계속 나눠, 충분히 작아지면 칸으로 넣는다. 길고 얇은 삼각형도 칸이 넓이만큼만 생긴다.
    private void Split(Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector3 normal, List<Cell> cells)
    {
        float ab = (b - a).sqrMagnitude;
        float bc = (c - b).sqrMagnitude;
        float ca = (a - c).sqrMagnitude;
        // 가장 긴 변이 a-b가 되게 돌린다.
        if (bc > ab && bc >= ca) (a, b, c, uvA, uvB, uvC, ab) = (b, c, a, uvB, uvC, uvA, bc);
        else if (ca > ab) (a, b, c, uvA, uvB, uvC, ab) = (c, a, b, uvC, uvA, uvB, ca);

        if (ab > MaxCellEdge * MaxCellEdge)
        {
            Vector3 middle = (a + b) * 0.5f;
            Vector2 uvMiddle = (uvA + uvB) * 0.5f;
            Split(a, middle, c, uvA, uvMiddle, uvC, normal, cells);
            Split(middle, b, c, uvMiddle, uvB, uvC, normal, cells);
            return;
        }

        Vector3 position = (a + b + c) / 3f;
        Vector3Int key = GetChunk(position);
        if (!_chunks.TryGetValue(key, out List<int> chunk)) _chunks[key] = chunk = new List<int>();
        chunk.Add(cells.Count);
        cells.Add(new Cell { Position = position, Normal = normal, Area = Vector3.Cross(b - a, c - a).magnitude * 0.5f });

        if (!_chunkUvs.TryGetValue(key, out Vector4 range)) range = new Vector4(1f, 1f, 0f, 0f);
        Vector2 min = Vector2.Min(uvA, Vector2.Min(uvB, uvC));
        Vector2 max = Vector2.Max(uvA, Vector2.Max(uvB, uvC));
        _chunkUvs[key] = new Vector4(Mathf.Min(range.x, min.x), Mathf.Min(range.y, min.y), Mathf.Max(range.z, max.x), Mathf.Max(range.w, max.y));
    }

    private static Vector3Int GetChunk(Vector3 position) => Vector3Int.FloorToInt(position / ChunkSize);

    private static void Pack(in PaintStroke stroke, int i)
    {
        A[i] = ToVector4(stroke.Center, stroke.Radius);
        B[i] = ToVector4(stroke.Normal, stroke.IsLine ? 0f : stroke.Stretch);
        C[i] = ToVector4(stroke.IsLine ? stroke.End : stroke.Forward, stroke.Growth);
        D[i] = new Vector4(stroke.EdgeNoise, stroke.FingerLength, stroke.FingerCount, stroke.Seed);
        Colors[i] = stroke.Color.linear;
    }

    private static Vector4 ToVector4(Vector3 xyz, float w) => new(xyz.x, xyz.y, xyz.z, w);

    private static RenderTexture CreateTexture(int size)
    {
        // 색은 sRGB로 저장해야 어두운 색도 단계가 뭉개지지 않는다.
        var texture = new RenderTexture(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
        {
            name = "Paint",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = texture;
        GL.Clear(false, true, new Color(1f, 1f, 1f, 0f));
        RenderTexture.active = previous;
        return texture;
    }

    private void ReleaseTexture()
    {
        if (_texture == null) return;
        _texture.Release();
        Destroy(_texture);
        _texture = null;
    }

    /// <summary>판정 칸 하나</summary>
    public struct Cell
    {
        public Vector3 Position;
        public Vector3 Normal;
        public float Area; // m²
        public Color Color;
        public byte PlayerNumber;
        public bool IsPainted;
    }
}
