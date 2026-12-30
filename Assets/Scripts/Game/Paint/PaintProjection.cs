using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 보이지 않는 판에 칠한 것을 눈에 보이는 모양 위에 비추는 정보. PaintWall이 만들고 PaintSurface가 그릴 때 쓴다.
/// </summary>
public class PaintProjection
{
    private static readonly int ModeId = Shader.PropertyToID("_ProjectMode");
    private static readonly int MatrixId = Shader.PropertyToID("_ProjectMatrix");
    private static readonly int MinId = Shader.PropertyToID("_ProjectMin");
    private static readonly int MaxId = Shader.PropertyToID("_ProjectMax");
    private static readonly int FacesId = Shader.PropertyToID("_ProjectFaces");

    private readonly Vector3 _min;
    private readonly Vector3 _max;
    private readonly float _reach;
    private readonly bool _isRing;
    private readonly Vector4[] _faces = new Vector4[5]; // 면이 텍스처에서 차지하는 자리 (왼쪽, 아래, 너비, 높이). 0이면 칠하지 않는 면
    private readonly List<Target> _targets = new();

    /// <summary>판 메시</summary>
    public Mesh Mesh { get; private set; }

    /// <summary>텍스처 한 변에 담는 길이 (m)</summary>
    public float Length { get; }

    /// <summary>둥근 것은 min이 가운데 아래이고, max의 x가 반지름만큼, y가 높이만큼 크다.</summary>
    public PaintProjection(Vector3 min, Vector3 max, float reach, float length, bool isRing)
    {
        _min = min;
        _max = max;
        _reach = reach;
        _isRing = isRing;
        Length = length;
    }

    /// <summary>면이 텍스처에서 차지하는 자리를 정한다.</summary>
    public void SetFace(int index, Vector4 rect) => _faces[index] = rect;

    /// <summary>판 메시를 만든다. 다 쓰면 Mesh를 지워야 한다.</summary>
    public void SetMesh(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
    {
        Mesh = new Mesh { name = "PaintWall" };
        Mesh.SetVertices(vertices);
        Mesh.SetNormals(normals);
        Mesh.SetUVs(1, uvs);
        Mesh.SetTriangles(triangles, 0);
    }

    /// <summary>칠을 비출 보이는 모양을 넣는다.</summary>
    public void Add(MeshRenderer renderer) =>
        _targets.Add(new Target(renderer, renderer.GetComponent<MeshFilter>().sharedMesh, renderer.localToWorldMatrix));

    /// <summary>셰이더가 위치로 칠 자리를 찾는 데 쓰는 값을 넣는다.</summary>
    public void SetProperties(MaterialPropertyBlock properties, Transform transform)
    {
        properties.SetFloat(ModeId, _isRing ? 2f : 1f);
        properties.SetMatrix(MatrixId, transform.worldToLocalMatrix);
        properties.SetVector(MinId, new Vector4(_min.x, _min.y, _min.z, _reach));
        properties.SetVector(MaxId, _max);
        properties.SetVectorArray(FacesId, _faces);
    }

    /// <summary>보이는 모양 위에 칠을 그린다.</summary>
    public void Draw(in RenderParams renderParams)
    {
        for (int i = _targets.Count - 1; i >= 0; i--)
        {
            Target target = _targets[i];
            // 회전목마처럼 움직이는 것은 칠이 미끄러져 보여서 뺀다.
            if (target.Renderer == null || target.Renderer.localToWorldMatrix != target.Matrix)
            {
                _targets.RemoveAt(i);
                continue;
            }
            for (int submesh = 0; submesh < target.Mesh.subMeshCount; submesh++)
            {
                Graphics.RenderMesh(renderParams, target.Mesh, submesh, target.Matrix);
            }
        }
    }

    private readonly struct Target
    {
        public readonly MeshRenderer Renderer;
        public readonly Mesh Mesh;
        public readonly Matrix4x4 Matrix;

        public Target(MeshRenderer renderer, Mesh mesh, Matrix4x4 matrix)
        {
            Renderer = renderer;
            Mesh = mesh;
            Matrix = matrix;
        }
    }
}
