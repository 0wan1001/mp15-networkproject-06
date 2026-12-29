using UnityEngine;

/// <summary>
/// 벽과 경사면을 따라 흘러내리는 줄기들. 끝에 둥글게 뭉친 액체가 내려가며 지나간 자리를 칠한다. PaintManager가 쓴다.
/// </summary>
public class PaintDrips
{
    private const float MinSlope = 0.17f; // 기울기의 sin 값. 약 10도보다 완만하면 흐르지 않는다
    private const float StopSpeed = 0.03f; // m/s
    private const float SettleDuration = 0.7f; // 초. 멈춘 뒤 뭉친 끝이 납작해지는 시간
    private const float SurfaceProbe = 0.15f; // m. 표면에서 이만큼 떨어져 다시 표면을 찾는다

    private readonly PaintManager _manager;
    private readonly PaintInstancer _instancer;
    private readonly Drip[] _drips;

    public PaintDrips(PaintManager manager, Mesh mesh, Material material)
    {
        _manager = manager;
        _instancer = new PaintInstancer(mesh, material, "_LiquidColor", "_LiquidA");
        _drips = new Drip[manager.Settings.Optimization.MaxDrips];
    }

    /// <summary>흐르는 줄기 수</summary>
    public int Count { get; private set; }

    /// <summary>부딪힌 자국에서 흐르기 시작한다. 바닥처럼 평평하면 아무것도 하지 않는다.</summary>
    public void Start(in PaintHit hit, float radius)
    {
        PaintSettings.DripSettings settings = _manager.Settings.Drip;
        Vector3 flow = Vector3.ProjectOnPlane(Vector3.down, hit.Normal);
        float slope = flow.magnitude;
        bool isCeiling = hit.Normal.y < -0.5f;
        if (slope < MinSlope && !isCeiling) return;

        var random = new PaintRandom(hit.Seed ^ 0x1b873593);
        float amount = isCeiling ? 0.7f : Mathf.InverseLerp(MinSlope, 0.8f, slope);
        int count = Mathf.RoundToInt(settings.Count * Mathf.Lerp(0.4f, 1f, amount) * random.Range(0.7f, 1.3f));
        Vector3 down = slope > 0.01f ? flow / slope : random.OnPlane(hit.Normal);
        Vector3 side = Vector3.Cross(hit.Normal, down);

        for (int i = 0; i < count && Count < _drips.Length; i++)
        {
            // 옆으로 고르게 나눈 뒤 흔들어서, 줄기가 한곳에 몰리지 않게 한다.
            float across = ((i + random.Range(0.1f, 0.9f)) / count * 2f - 1f) * 0.75f;
            float below = Mathf.Sqrt(1f - across * across) * random.Range(0.25f, 0.6f);
            float width = settings.Width * random.Range(0.55f, 1.5f) * Mathf.Clamp(radius, 0.4f, 1.6f);
            float isLong = random.Range(0f, 1f);
            _drips[Count++] = new Drip
            {
                Position = hit.Position + side * (across * radius) + down * (below * radius),
                Normal = hit.Normal,
                Width = width,
                Length = settings.Length * Mathf.Lerp(0.2f, 1.3f, isLong * isLong) * Mathf.Lerp(0.3f, 1f, amount),
                Speed = settings.Speed * random.Range(0.45f, 1.3f),
                Delay = settings.Delay * random.Range(0.6f, 2.2f),
                Sway = random.Range(-1f, 1f),
                Detaches = random.Range(0f, 1f) < settings.DetachChance,
                Source = hit,
                Seed = random.NextSeed(),
                IsCeiling = isCeiling,
            };
        }
    }

    /// <summary>시간을 보내고 지나간 자리를 칠한다.</summary>
    public void Update(float deltaTime)
    {
        for (int i = Count - 1; i >= 0; i--)
        {
            ref Drip drip = ref _drips[i];
            drip.Age += deltaTime;
            if (drip.StopAge > 0f)
            {
                if (drip.Age - drip.StopAge > SettleDuration)
                {
                    _drips[i] = _drips[--Count];
                    continue;
                }
            }
            else if (drip.Age > drip.Delay)
            {
                if (!drip.HasStarted) Begin(ref drip);
                if (drip.IsCeiling) Detach(ref drip);
                else Move(ref drip, deltaTime);
            }
            Draw(drip);
        }
        _instancer.Draw();
    }

    /// <summary>모두 없앤다.</summary>
    public void Clear() => Count = 0;

    private void Begin(ref Drip drip)
    {
        drip.HasStarted = true;
        drip.LastPainted = drip.Position;
        // 벽 모서리 밖으로 삐져나온 자리에서 시작했으면 흐르지 않는다.
        if (!TryFindSurface(drip.Position, drip.Normal, out RaycastHit surface)) drip.StopAge = drip.Age;
        else drip.Position = drip.LastPainted = surface.point;
    }

    private void Move(ref Drip drip, float deltaTime)
    {
        if (drip.StopAge > 0f) return;
        PaintSettings.DripSettings settings = _manager.Settings.Drip;
        Vector3 flow = Vector3.ProjectOnPlane(Vector3.down, drip.Normal);
        float slope = flow.magnitude;
        float flowTime = drip.Age - drip.Delay;
        // 모인 액체가 천천히 움직이기 시작하고, 걸쭉해서 점점 느려진다.
        float speed = drip.Speed * Mathf.Lerp(1f, slope, settings.GravityInfluence)
            * Mathf.Clamp01(flowTime * 4f + 0.15f) * Mathf.Exp(-settings.Viscosity * flowTime);
        if (speed < StopSpeed || drip.Travelled > drip.Length || flowTime > settings.Duration || slope < MinSlope)
        {
            if (drip.Detaches) Detach(ref drip);
            else Stop(ref drip);
            return;
        }

        Vector3 down = flow / slope;
        Vector3 side = Vector3.Cross(drip.Normal, down);
        Vector3 step = (down + side * (Mathf.Sin(drip.Travelled * 5f + drip.Seed % 7) * 0.12f * drip.Sway)) * (speed * deltaTime);

        // 바닥이나 턱에 닿으면 그 위에 작게 고인다.
        Vector3 lifted = drip.Position + drip.Normal * 0.03f;
        if (_manager.TryHit(lifted, 0f, down * (speed * deltaTime + drip.Width), out RaycastHit ground)
            && Vector3.Dot(ground.normal, drip.Normal) < 0.7f)
        {
            PaintLine(ref drip, ground.point);
            _manager.SplatDroplet(new PaintHit(ground.point, ground.normal, down * 0.5f, drip.Width * 1.3f, drip.Source.Color,
                drip.Source.PlayerNumber, drip.Seed, PaintManager.IsPaintable(ground.collider)));
            drip.StopAge = drip.Age;
            return;
        }

        if (!TryFindSurface(drip.Position + step, drip.Normal, out RaycastHit surface))
        {
            Detach(ref drip);
            return;
        }
        drip.Travelled += step.magnitude;
        drip.Position = surface.point;
        drip.Normal = surface.normal;
        if ((drip.Position - drip.LastPainted).sqrMagnitude > drip.Width * drip.Width * 0.15f) PaintLine(ref drip, drip.Position);
    }

    // 끝에 뭉친 액체가 떨어져 나간다.
    private void Detach(ref Drip drip)
    {
        Stop(ref drip);
        Vector3 position = drip.Position + drip.Normal * (drip.Width * 1.6f);
        _manager.AddDroplet(position, drip.Normal * 0.15f, drip.Width * 1.15f, drip.Source, drip.Seed);
    }

    private void Stop(ref Drip drip)
    {
        drip.StopAge = drip.Age;
        PaintLine(ref drip, drip.Position);
        // 끝은 줄기보다 굵고 둥글게 남는다.
        var end = CreateLine(drip, drip.Position, drip.Position, drip.Width * 1.4f);
        _manager.Paint(end);
        _manager.Claim(end);
    }

    private void PaintLine(ref Drip drip, Vector3 position)
    {
        // 내려갈수록 조금 가늘어진다.
        float width = drip.Width * Mathf.Lerp(1f, 0.7f, drip.Travelled / Mathf.Max(drip.Length, 0.01f));
        PaintStroke line = CreateLine(drip, drip.LastPainted, position, width);
        _manager.Paint(line);
        _manager.Claim(line);
        drip.LastPainted = position;
    }

    private static PaintStroke CreateLine(in Drip drip, Vector3 start, Vector3 end, float width) => new()
    {
        Center = start, End = end, Normal = drip.Normal, Radius = width, IsLine = true,
        Color = drip.Source.Color, PlayerNumber = drip.Source.PlayerNumber,
    };

    private bool TryFindSurface(Vector3 position, Vector3 normal, out RaycastHit surface) =>
        _manager.TryHit(position + normal * SurfaceProbe, 0f, -normal * (SurfaceProbe * 2f), out surface)
        && PaintManager.IsPaintable(surface.collider);

    private void Draw(in Drip drip)
    {
        // 얼룩이 퍼지기 전에 맺히면 따로 튄 물방울처럼 보여서, 거의 퍼진 다음에 자라게 한다.
        float spread = _manager.Settings.Splash.Duration * 0.45f;
        float gathering = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(spread, Mathf.Max(drip.Delay, spread + 0.1f), drip.Age));
        float settling = drip.StopAge > 0f ? 1f - Mathf.Clamp01((drip.Age - drip.StopAge) / SettleDuration) : 1f;
        float thickness = gathering * settling;
        if (thickness <= 0.02f) return;

        Vector3 down = Vector3.ProjectOnPlane(Vector3.down, drip.Normal);
        if (down.sqrMagnitude < 0.01f) down = Vector3.ProjectOnPlane(Vector3.forward, drip.Normal);
        // 천장에서는 아래로 길게 맺힌다.
        float height = drip.Width * (drip.IsCeiling ? 2.6f : 1.1f) * thickness;
        var scale = new Vector3(drip.Width * 1.35f * gathering, height, drip.Width * 1.6f * gathering);
        _instancer.Add(Matrix4x4.TRS(drip.Position, Quaternion.LookRotation(down, drip.Normal), scale), drip.Source.Color.linear,
            new Vector4(1f, drip.IsCeiling ? 0f : 1.1f, 0.05f, drip.Age * 3f + drip.Seed % 63));
    }

    private struct Drip
    {
        public Vector3 Position; // 줄기 끝
        public Vector3 Normal;
        public Vector3 LastPainted;
        public PaintHit Source;
        public float Width; // m. 반지름
        public float Length; // m
        public float Travelled; // m
        public float Speed; // m/s
        public float Delay; // 초
        public float Age; // 초
        public float StopAge; // 초. 0이면 아직 흐르는 중
        public float Sway;
        public int Seed;
        public bool Detaches;
        public bool HasStarted;
        public bool IsCeiling;
    }
}
