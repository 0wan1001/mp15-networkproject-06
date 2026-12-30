using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 페인트 전체를 관리한다. 날리기, 터뜨리기, 칠하기, 누구 색인지 조회하기는 모두 여기로 부른다. 씬에 하나만 둔다.
/// </summary>
public class PaintManager : MonoBehaviour
{
    private static readonly int LookId = Shader.PropertyToID("_PaintLook");
    private static readonly int Look2Id = Shader.PropertyToID("_PaintLook2");
    private static readonly int GravityId = Shader.PropertyToID("_PaintGravity");
    private static readonly int OutlineId = Shader.PropertyToID("_PaintOutlineWidth");

    [Tooltip("페인트 값을 모아 둔 에셋")]
    [SerializeField] private PaintSettings _settings;

    [Tooltip("효과를 줄일지 정할 때 쓰는 카메라")]
    [SerializeField] private Camera _camera;

    [Header("머티리얼")]
    [Tooltip("날아가는 덩어리와 방울 (Hidden/Paint/Liquid)")]
    [SerializeField] private Material _liquidMaterial;

    [Tooltip("3D 물튀김 (Hidden/Paint/Splash)")]
    [SerializeField] private Material _splashMaterial;

    [Tooltip("칠해진 자국 (Hidden/Paint/Surface)")]
    [SerializeField] private Material _surfaceMaterial;

    [Tooltip("텍스처에 칠하기 (Hidden/Paint/Stamp)")]
    [SerializeField] private Material _stampMaterial;

    private readonly List<PaintSurface> _surfaces = new();
    private readonly Dictionary<int, RenderTexture> _spares = new();
    private readonly Plane[] _viewPlanes = new Plane[6];

    private CommandBuffer _commands;
    private Mesh _ballMesh;
    private Mesh _dropMesh;
    private Mesh _splashMesh;
    private PaintProjectiles _projectiles;
    private PaintSplashes _splashes;
    private PaintDrips _drips;

    /// <summary>큰 덩어리가 터질 때 알린다. 소리나 카메라 흔들림을 여기에 연결한다.</summary>
    public event Action<PaintHit> OnSplatted;

    /// <summary>큰 얼룩이 다 퍼졌을 때 그 모양을 알린다. 작은 방울과 흐르는 줄기는 알리지 않는다. PaintScore가 듣는다.</summary>
    public event Action<PaintStroke> OnSplatSpread;

    /// <summary>페인트 값</summary>
    public PaintSettings Settings => _settings;

    /// <summary>작은 방울들</summary>
    public PaintDroplets Droplets { get; private set; }

    /// <summary>날아가는 덩어리들</summary>
    public PaintProjectiles Projectiles => _projectiles;

    /// <summary>3D로 보이는 물튀김 수</summary>
    public int SplashCount => _splashes.VisibleCount;

    /// <summary>흐르는 줄기 수</summary>
    public int DripCount => _drips.Count;

    /// <summary>칠할 수 있는 표면들</summary>
    public IReadOnlyList<PaintSurface> Surfaces => _surfaces;

    private void Awake()
    {
        _commands = new CommandBuffer { name = "Paint" };
        _ballMesh = PaintMeshes.CreateBall(28, 18);
        _dropMesh = PaintMeshes.CreateBall(12, 8);
        _splashMesh = PaintMeshes.CreateSplash(112, 44);
        _projectiles = new PaintProjectiles(this, _ballMesh, _liquidMaterial);
        _splashes = new PaintSplashes(this, _splashMesh, _splashMaterial);
        Droplets = new PaintDroplets(this, _dropMesh, _liquidMaterial);
        _drips = new PaintDrips(this, _dropMesh, _liquidMaterial);
        foreach (PaintSurface surface in FindObjectsByType<PaintSurface>(FindObjectsSortMode.None)) Register(surface);
    }

    private void OnDestroy()
    {
        _commands.Release();
        Destroy(_ballMesh);
        Destroy(_dropMesh);
        Destroy(_splashMesh);
        foreach (RenderTexture spare in _spares.Values)
        {
            spare.Release();
            Destroy(spare);
        }
    }

    // 쏘는 쪽이 Update에서 끝난 다음에 움직여야 새로 쏜 것이 한 프레임 늦지 않는다.
    private void LateUpdate()
    {
        GeometryUtility.CalculateFrustumPlanes(_camera, _viewPlanes);
        SendLook();
        _projectiles.Update(Time.deltaTime);
        Droplets.Update(Time.deltaTime);
        _splashes.Update(Time.deltaTime);
        _drips.Update(Time.deltaTime);
        foreach (PaintSurface surface in _surfaces)
        {
            surface.Flush(_commands, _stampMaterial, _spares);
            surface.Draw();
        }
    }

    /// <summary>나중에 생긴 표면을 칠할 수 있게 넣는다. 처음부터 씬에 있던 것은 알아서 들어가고, 이미 있으면 넘어간다.</summary>
    public void Register(PaintSurface surface)
    {
        if (_surfaces.Contains(surface)) return;
        if (surface.Initialize(_settings.Optimization, _surfaceMaterial)) _surfaces.Add(surface);
    }

    /// <summary>페인트를 날린다. size는 덩어리 반지름(m)이다. 이미 너무 많이 날아가고 있으면 false.</summary>
    public bool Launch(Vector3 position, Vector3 velocity, float size, Color color, byte playerNumber, int seed)
    {
        var source = new PaintHit(position, Vector3.up, velocity, size, color, playerNumber, seed, false);
        if (!_projectiles.Add(source)) return false;

        if (!_settings.Droplet.IsEnabled) return true;
        var random = new PaintRandom(seed ^ 0x2545f491);
        int count = Mathf.RoundToInt(_settings.Projectile.MuzzleDrops * _settings.Optimization.EffectQuality);
        for (int i = 0; i < count; i++)
        {
            Vector3 side = random.OnPlane(velocity.normalized) * random.Range(0.4f, 2.2f);
            Droplets.Add(position, velocity * random.Range(0.12f, 0.4f) + side, size * random.Range(0.1f, 0.24f), source, false, random.NextSeed());
        }
        return true;
    }

    /// <summary>페인트를 터뜨린다. 물튀김, 방울, 흘러내림, 칠하기가 모두 시작된다.</summary>
    public void Splat(in PaintHit hit)
    {
        PaintSettings.SplashSettings settings = _settings.Splash;
        float strength = Mathf.Lerp(1f, Mathf.Clamp(hit.Velocity.magnitude / settings.ReferenceSpeed, 0.35f, 1.8f), settings.Force);
        float radius = hit.Size * settings.Radius * strength;
        bool isVisible = IsVisible(hit.Position, radius);

        _splashes.Add(hit, radius, strength, isVisible, false);
        if (_settings.Droplet.IsEnabled) Droplets.Burst(hit, radius, strength, isVisible);
        if (hit.IsPaintable) _drips.Start(hit, radius);
        OnSplatted?.Invoke(hit);
    }

    /// <summary>방울이 떨어진 자리를 칠한다. 다시 방울을 만들지 않아서 끝없이 늘어나지 않는다.</summary>
    public void SplatDroplet(in PaintHit hit)
    {
        float radius = hit.Size * _settings.Droplet.PaintRadius;
        _splashes.Add(hit, radius, 0.7f, radius > 0.1f && IsVisible(hit.Position, radius), true);
    }

    /// <summary>방울과 벽 끝을 넘어간 페인트가 떨어지는 중력 (m/s²)</summary>
    public float DropletGravity => _settings.Shooting.Gravity * _settings.Droplet.GravityMultiplier;

    /// <summary>줄기나 벽 끝에서 떨어진 방울을 만든다. 떨어진 자리를 칠한다.</summary>
    public void AddDroplet(Vector3 position, Vector3 velocity, float size, in PaintHit source, int seed) =>
        Droplets.Add(position, velocity, size, source, true, seed);

    /// <summary>모양 하나를 이번 프레임에 칠한다. 화면에만 보이고, 판정은 Claim이 바꾼다.</summary>
    public void Paint(in PaintStroke stroke)
    {
        Bounds bounds = stroke.Bounds;
        foreach (PaintSurface surface in _surfaces)
        {
            if (surface.Bounds.Intersects(bounds)) surface.AddStroke(stroke);
        }
    }

    /// <summary>모양 안의 판정 칸을 칠한 사람의 것으로 바꾼다.</summary>
    public void Claim(in PaintStroke stroke)
    {
        Bounds bounds = stroke.Bounds;
        foreach (PaintSurface surface in _surfaces)
        {
            if (surface.Bounds.Intersects(bounds)) surface.Claim(stroke);
        }
    }

    /// <summary>큰 얼룩이 다 퍼졌다고 알린다. PaintSplashes가 부른다.</summary>
    public void FinishSpread(in PaintStroke stroke) => OnSplatSpread?.Invoke(stroke);

    /// <summary>그 자리가 칠해져 있으면 true와 함께 색과 플레이어 번호를 준다. normal은 표면이 바라보는 방향이다.</summary>
    public bool TryGetPaint(Vector3 position, Vector3 normal, out Color color, out byte playerNumber)
    {
        float distance = 0.3f; // m. 칸(0.25m)보다 조금 넓게 찾는다
        PaintSurface.Cell nearest = default;
        foreach (PaintSurface surface in _surfaces)
        {
            Bounds bounds = surface.Bounds;
            if (bounds.SqrDistance(position) > distance * distance) continue;
            if (surface.TryFindCell(position, normal, ref distance, out PaintSurface.Cell cell)) nearest = cell;
        }
        color = nearest.Color;
        playerNumber = nearest.PlayerNumber;
        return nearest.IsPainted;
    }

    /// <summary>플레이어마다 칠한 넓이(m²)를 areas[플레이어 번호]에 담고 전체 넓이를 돌려준다.</summary>
    public float GetAreas(float[] areas)
    {
        Array.Clear(areas, 0, areas.Length);
        float total = 0f;
        foreach (PaintSurface surface in _surfaces) total += surface.AddAreas(areas);
        return total;
    }

    /// <summary>칠한 것과 진행 중인 효과를 모두 지운다.</summary>
    public void Clear()
    {
        _projectiles.Clear();
        _splashes.Clear();
        Droplets.Clear();
        _drips.Clear();
        foreach (PaintSurface surface in _surfaces) surface.Clear();
    }

    /// <summary>플레이어 번호(1~4)의 페인트 색. 대기실에서 정한 색이고, 방 없이 테스트할 때는 PaintSettings의 색이다.</summary>
    public Color GetPlayerColor(int playerNumber) =>
        RoomSlots.Instance != null && RoomSlots.Instance.TryGetSlot(playerNumber, out RoomSlot slot)
            ? RoomSlots.Instance.GetColor(slot)
            : _settings.Colors[playerNumber - 1];

    /// <summary>칠할 수 있는 물체인지</summary>
    public static bool IsPaintable(Collider collider) => collider.TryGetComponent(out PaintSurface _);

    /// <summary>step만큼 움직일 때 처음 부딪히는 것을 찾는다. 지나는 길 전체를 봐서 얇은 벽도 뚫지 않는다. radius가 0이면 가는 선이다.</summary>
    public bool TryHit(Vector3 position, float radius, Vector3 step, out RaycastHit hit)
    {
        float distance = step.magnitude;
        return radius > 0f
            ? Physics.SphereCast(position, radius, step, out hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            : Physics.Raycast(position, step, out hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    private bool IsVisible(Vector3 position, float radius)
    {
        float maxDistance = _settings.Optimization.EffectDistance;
        return (position - _camera.transform.position).sqrMagnitude < maxDistance * maxDistance
            && GeometryUtility.TestPlanesAABB(_viewPlanes, new Bounds(position, Vector3.one * (radius * 4f)));
    }

    private void SendLook()
    {
        PaintSettings.MaterialSettings look = _settings.Material;
        Shader.SetGlobalVector(LookId, new Vector4(look.Smoothness, look.Specular, look.EdgeHighlight, look.NormalStrength));
        Shader.SetGlobalVector(Look2Id, new Vector4(look.NoiseScale, look.SurfaceMovement, look.Thickness, look.Wetness));
        Shader.SetGlobalFloat(OutlineId, look.OutlineWidth);
        Shader.SetGlobalFloat(GravityId, DropletGravity);
    }
}
