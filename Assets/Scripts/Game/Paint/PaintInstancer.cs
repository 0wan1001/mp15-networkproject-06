using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 같은 메시 여러 개를 한 번에 그린다. 매 프레임 Add로 모으고 Draw로 그린다. GameObject를 만들지 않는다.
/// </summary>
public class PaintInstancer
{
    private const int BatchSize = 128; // 개. 셰이더 상수 버퍼(64KB)에 들어가는 만큼

    private readonly Mesh _mesh;
    private readonly RenderParams _renderParams;
    private readonly int[] _propertyIds;
    private readonly Vector4[][] _values;
    private readonly Matrix4x4[] _matrices = new Matrix4x4[BatchSize];
    private int _count;

    /// <summary>propertyNames는 셰이더의 인스턴스 값 이름이고, Add에 같은 순서로 넣는다.</summary>
    public PaintInstancer(Mesh mesh, Material material, params string[] propertyNames)
    {
        _mesh = mesh;
        _renderParams = new RenderParams(material)
        {
            worldBounds = new Bounds(Vector3.zero, Vector3.one * 10000f),
            shadowCastingMode = ShadowCastingMode.On,
            receiveShadows = true,
            matProps = new MaterialPropertyBlock(),
        };
        _propertyIds = new int[propertyNames.Length];
        _values = new Vector4[propertyNames.Length][];
        for (int i = 0; i < propertyNames.Length; i++)
        {
            _propertyIds[i] = Shader.PropertyToID(propertyNames[i]);
            _values[i] = new Vector4[BatchSize];
        }
    }

    /// <summary>하나를 이번 프레임에 그릴 목록에 넣는다.</summary>
    public void Add(in Matrix4x4 matrix, Vector4 value0, Vector4 value1, Vector4 value2 = default, Vector4 value3 = default,
        Vector4 value4 = default, Vector4 value5 = default, Vector4 value6 = default)
    {
        _matrices[_count] = matrix;
        _values[0][_count] = value0;
        _values[1][_count] = value1;
        if (_values.Length > 2)
        {
            _values[2][_count] = value2;
            _values[3][_count] = value3;
            _values[4][_count] = value4;
            _values[5][_count] = value5;
            _values[6][_count] = value6;
        }
        if (++_count == BatchSize) Draw();
    }

    /// <summary>모은 것을 그리고 비운다.</summary>
    public void Draw()
    {
        if (_count == 0) return;
        for (int i = 0; i < _propertyIds.Length; i++) _renderParams.matProps.SetVectorArray(_propertyIds[i], _values[i]);
        Graphics.RenderMeshInstanced(_renderParams, _mesh, 0, _matrices, _count);
        _count = 0;
    }
}
