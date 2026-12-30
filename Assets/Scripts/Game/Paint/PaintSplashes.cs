using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 부딪힌 페인트가 솟고 퍼지고 가라앉는 과정. 같은 퍼진 정도로 3D 물튀김과 표면의 칠을 함께 키운다. PaintManager가 쓴다.
/// </summary>
public class PaintSplashes
{
    private const float SquashDuration = 0.08f; // 초. 눌린 덩어리가 퍼져 없어지는 시간
    private const float BreakTime = 0.5f; // 물튀김 시간의 비율. 벽 끝을 넘어간 부분이 덩어리로 끊어지기 시작한다
    private const float OverhangTail = 0.3f; // 초. 물튀김이 끝난 뒤에도 넘어간 부분이 더 떨어지는 시간
    private const float MinOverhangRadius = 0.3f; // m. 이보다 작은 자국은 벽 끝을 따지지 않는다
    private const float EdgeProbe = 0.15f; // m. 표면에서 이만큼 떨어져 표면이 있는지 본다
    private const int EdgeDirections = 16; // 개. 벽 끝을 찾아보는 방향
    private const float NoEdge = 10000f; // m

    private readonly PaintManager _manager;
    private readonly PaintInstancer _instancer;
    private readonly List<Splash> _splashes = new();

    public PaintSplashes(PaintManager manager, Mesh mesh, Material material)
    {
        _manager = manager;
        _instancer = new PaintInstancer(mesh, material, "_SplashColor", "_SplashA", "_SplashB", "_SplashC", "_SplashD",
            "_SplashE", "_SplashF");
    }

    /// <summary>3D로 보이는 물튀김 수</summary>
    public int VisibleCount { get; private set; }

    /// <summary>
    /// 터뜨린다. radius는 칠하는 반지름(m), strength는 부딪힌 세기(1이 보통)다. isVisible이 false면 칠하기만 한다.
    /// isDroplet은 작은 방울 자국인지다. 점수에 넣지 않는다.
    /// </summary>
    public void Add(in PaintHit hit, float radius, float strength, bool isVisible, bool isDroplet)
    {
        PaintSettings.SplashSettings settings = _manager.Settings.Splash;
        var random = new PaintRandom(hit.Seed);

        // 비스듬히 부딪히면 날아가던 쪽으로, 경사면이면 아래쪽으로도 길어진다.
        float speed = hit.Velocity.magnitude;
        Vector3 slide = Vector3.ProjectOnPlane(hit.Velocity, hit.Normal) / Mathf.Max(speed, 0.01f);
        Vector3 flow = Vector3.ProjectOnPlane(Vector3.down, hit.Normal);
        Vector3 pull = slide + flow * 0.3f;
        Vector3 forward = pull.magnitude > 0.1f ? pull.normalized : random.OnPlane(hit.Normal);
        float oblique = slide.sqrMagnitude * Mathf.Clamp01(speed / settings.ReferenceSpeed);
        float stretch = 1f + settings.ObliqueStretch * oblique + 0.2f * flow.magnitude;

        // 작은 방울 자국은 가지 없이 동그스름하게 남는다.
        float detail = Mathf.Clamp01(radius / 0.6f);
        var stroke = new PaintStroke
        {
            Center = hit.Position + slide * (radius * (stretch - 1f)),
            Normal = hit.Normal,
            Forward = forward,
            Radius = radius * random.Range(0.88f, 1.12f),
            Stretch = stretch,
            EdgeNoise = settings.EdgeNoise * random.Range(0.6f, 1.2f) * detail,
            FingerLength = settings.FingerLength * random.Range(0.5f, 1.2f) * Mathf.Min(strength, 1.3f) * detail,
            FingerCount = Mathf.Max(3f, Mathf.Round(settings.SpikeCount * random.Range(0.7f, 1.4f))),
            Seed = random.Range(0f, 1f),
            Color = hit.Color,
            PlayerNumber = hit.PlayerNumber,
        };

        Vector4 edges01 = new(0f, NoEdge, 0f, NoEdge), edges23 = edges01;
        bool hasOverhang = radius > MinOverhangRadius && FindEdges(stroke, hit.Position, ref edges01, ref edges23);

        isVisible &= VisibleCount < _manager.Settings.Optimization.MaxSplashes;
        if (isVisible) VisibleCount++;
        _splashes.Add(new Splash
        {
            Stroke = stroke,
            Source = hit,
            Edges01 = edges01,
            Edges23 = edges23,
            HasOverhang = hasOverhang,
            OverhangSpeed = Mathf.Max(-Vector3.Dot(hit.Velocity, hit.Normal), 0f) * settings.OverhangSpeed,
            IsVisible = isVisible,
            IsDroplet = isDroplet,
            Matrix = Matrix4x4.TRS(stroke.Center + hit.Normal * 0.005f, Quaternion.LookRotation(forward, hit.Normal), Vector3.one),
            Duration = settings.Duration * random.Range(0.88f, 1.15f),
            CrownHeight = stroke.Radius * settings.CrownHeight * strength * Mathf.Lerp(settings.WallCrown, 1f, hit.Normal.y),
            Lean = oblique * 0.45f,
            Size = hit.Size,
        });
    }

    /// <summary>시간을 보내고 칠과 메시를 갱신한다.</summary>
    public void Update(float deltaTime)
    {
        PaintSettings.SplashSettings settings = _manager.Settings.Splash;
        int kept = 0;
        for (int i = 0; i < _splashes.Count; i++)
        {
            Splash splash = _splashes[i];
            splash.Age += deltaTime;
            float time = Mathf.Clamp01(splash.Age / splash.Duration);
            float spread = Mathf.Clamp01(time * settings.SpreadSpeed);
            bool isFinished = time >= 1f;
            splash.Stroke.Growth = isFinished ? 1f : Mathf.Clamp01(settings.SpreadCurve.Evaluate(spread));

            if (splash.Source.IsPaintable)
            {
                // 다 퍼진 뒤에는 같은 자리를 다시 칠하지 않는다.
                if (!splash.IsSpread) _manager.Paint(splash.Stroke);
                if (spread >= 1f && !splash.IsSpread || isFinished && !splash.IsSpread)
                {
                    _manager.Claim(splash.Stroke);
                    if (!splash.IsDroplet) _manager.FinishSpread(splash.Stroke);
                    splash.IsSpread = true;
                }
            }
            if (splash.HasOverhang && !splash.IsBroken && time >= BreakTime)
            {
                BreakOverhang(splash, settings);
                splash.IsBroken = true;
            }
            if (splash.IsVisible) Draw(splash, time, settings);

            if (isFinished && (!splash.HasOverhang || splash.Age >= splash.Duration + OverhangTail))
            {
                if (splash.IsVisible) VisibleCount--;
                continue;
            }
            // 순서를 지켜야 나중에 쏜 색이 위에 온다.
            _splashes[kept++] = splash;
        }
        _splashes.RemoveRange(kept, _splashes.Count - kept);
        _instancer.Draw();
    }

    /// <summary>진행 중인 물튀김을 모두 없앤다.</summary>
    public void Clear()
    {
        _splashes.Clear();
        VisibleCount = 0;
    }

    private void Draw(in Splash splash, float time, PaintSettings.SplashSettings settings)
    {
        PaintStroke stroke = splash.Stroke;
        float squash = 1f - Mathf.Clamp01(splash.Age / SquashDuration);
        // 왕관이 가라앉을 때 가운데가 한 번 되솟는다.
        float rebound = Mathf.Sin(Mathf.Clamp01((time - 0.3f) / 0.45f) * Mathf.PI) * 0.35f;
        float bump = splash.Size * _manager.Settings.Projectile.Squash * (squash * squash + rebound);
        // 끝나면 표면 아래로 들어가고, 밑에 칠해진 같은 모양만 남는다.
        float film = Mathf.Lerp(stroke.Radius * 0.07f, -0.012f, time * time);

        _instancer.Add(splash.Matrix, stroke.Color.linear,
            new Vector4(stroke.Radius, stroke.Stretch, stroke.Growth, stroke.Seed),
            new Vector4(splash.CrownHeight * Mathf.Max(settings.CrownCurve.Evaluate(time), 0f), settings.CrownWidth, bump, film),
            new Vector4(stroke.EdgeNoise, stroke.FingerLength, stroke.FingerCount, settings.CrownIrregularity),
            new Vector4(splash.Lean, splash.Age, splash.OverhangSpeed, GetBreaking(splash)), splash.Edges01, splash.Edges23);
    }

    // 벽 끝을 넘어간 부분이 끊어진 정도 (0~1)
    private static float GetBreaking(in Splash splash)
    {
        float start = splash.Duration * BreakTime;
        return Mathf.Clamp01((splash.Age - start) / (splash.Duration + OverhangTail - start));
    }

    // 넘어간 부분에서 덩어리를 떼어 낸다. 메시와 같은 식으로 움직여서, 끊어진 자리에서 이어서 떨어진다.
    private void BreakOverhang(in Splash splash, PaintSettings.SplashSettings settings)
    {
        PaintStroke stroke = splash.Stroke;
        var random = new PaintRandom(splash.Source.Seed ^ 0x3c6ef372);
        for (int i = 0; i < settings.OverhangDrops; i++)
        {
            Vector3 offset = stroke.GetOutlineOffset(random.Range(0f, 2f * Mathf.PI)) * Mathf.Sqrt(random.Range(0.2f, 1f));
            float size = stroke.Radius * random.Range(0.05f, 0.13f);
            int seed = random.NextSeed();
            float beyond = GetBeyond(splash, offset);
            if (beyond < size) continue;

            // PaintSplash.shader의 Overhang과 같은 식이다.
            float fallTime = splash.Age * Mathf.SmoothStep(0f, 1f, beyond / (0.2f + 0.3f * stroke.Radius));
            Vector3 back = -stroke.Normal * splash.OverhangSpeed;
            Vector3 fall = Vector3.down * (_manager.DropletGravity * fallTime);
            Vector3 start = stroke.Center + offset + stroke.Normal * EdgeProbe;
            Vector3 step = (back + fall * 0.5f) * fallTime - stroke.Normal * EdgeProbe;
            // 벽 윗면에 이미 내려앉은 부분은 떨어지지 않는다.
            if (_manager.TryHit(start, 0f, step, out _)) continue;
            _manager.AddDroplet(start + step, back + fall, size, splash.Source, seed);
        }
    }

    // 벽 끝에서 바깥으로 나간 거리 (m). 0보다 작으면 아직 벽 위다.
    private static float GetBeyond(in Splash splash, Vector3 offset)
    {
        PaintStroke stroke = splash.Stroke;
        float x = Vector3.Dot(offset, Vector3.Cross(stroke.Normal, stroke.Forward));
        float z = Vector3.Dot(offset, stroke.Forward);
        Vector4 a = splash.Edges01, b = splash.Edges23;
        return Mathf.Max(
            Mathf.Max(Mathf.Sin(a.x) * x + Mathf.Cos(a.x) * z - a.y, Mathf.Sin(a.z) * x + Mathf.Cos(a.z) * z - a.w),
            Mathf.Max(Mathf.Sin(b.x) * x + Mathf.Cos(b.x) * z - b.y, Mathf.Sin(b.z) * x + Mathf.Cos(b.z) * z - b.w));
    }

    // 얼룩이 닿는 범위에서 벽이 끝나는 직선을 네 개까지 찾는다. 직선 하나는 (바깥쪽 각도, 가운데에서의 거리)다.
    private bool FindEdges(in PaintStroke stroke, Vector3 origin, ref Vector4 edges01, ref Vector4 edges23)
    {
        if (!HasSurface(origin, stroke.Normal)) return false;
        Vector3 right = Vector3.Cross(stroke.Normal, stroke.Forward);
        float reach = stroke.Reach + Vector3.Distance(origin, stroke.Center);
        int count = 0;
        for (int i = 0; i < EdgeDirections && count < 4; i++)
        {
            float turn = 2f * Mathf.PI * i / EdgeDirections;
            // 가까운 세 점이 한 직선에 있어야 벽 끝으로 본다. 모서리에 걸친 방향은 옆 방향이 찾는다.
            if (!TryFindEdge(stroke, origin, right, turn, reach, out Vector3 middle)
                || !TryFindEdge(stroke, origin, right, turn - 0.06f, reach, out Vector3 before)
                || !TryFindEdge(stroke, origin, right, turn + 0.06f, reach, out Vector3 after)) continue;
            Vector3 outward = Vector3.Cross(after - before, stroke.Normal).normalized;
            if (Vector3.Dot(outward, middle - origin) < 0f) outward = -outward;
            if (Mathf.Abs(Vector3.Dot(middle - before, outward)) > 0.03f) continue;

            // 바닥이나 다른 벽에 막혀 끝난 곳은 넘어갈 수 없다.
            Vector3 lift = stroke.Normal * EdgeProbe;
            if (_manager.TryHit(origin + lift, 0f, middle + outward * 0.1f - origin, out _)) continue;

            float angle = Mathf.Atan2(Vector3.Dot(outward, right), Vector3.Dot(outward, stroke.Forward));
            float distance = Vector3.Dot(middle - stroke.Center, outward);
            if (IsSameEdge(edges01.x, edges01.y, angle, distance) || IsSameEdge(edges01.z, edges01.w, angle, distance)
                || IsSameEdge(edges23.x, edges23.y, angle, distance)) continue;
            if (count == 0) (edges01.x, edges01.y) = (angle, distance);
            else if (count == 1) (edges01.z, edges01.w) = (angle, distance);
            else if (count == 2) (edges23.x, edges23.y) = (angle, distance);
            else (edges23.z, edges23.w) = (angle, distance);
            count++;
        }
        return count > 0;
    }

    private static bool IsSameEdge(float angle, float distance, float otherAngle, float otherDistance) =>
        Mathf.Abs(distance - otherDistance) < 0.2f && Mathf.Cos(angle - otherAngle) > 0.97f;

    private bool TryFindEdge(in PaintStroke stroke, Vector3 origin, Vector3 right, float turn, float reach, out Vector3 edge)
    {
        Vector3 direction = stroke.Forward * Mathf.Cos(turn) + right * Mathf.Sin(turn);
        edge = origin + direction * reach;
        if (HasSurface(edge, stroke.Normal)) return false;
        float inside = 0f, outside = reach;
        for (int i = 0; i < 10; i++)
        {
            float middle = (inside + outside) * 0.5f;
            if (HasSurface(origin + direction * middle, stroke.Normal)) inside = middle;
            else outside = middle;
        }
        edge = origin + direction * inside;
        return true;
    }

    private bool HasSurface(Vector3 position, Vector3 normal) =>
        _manager.TryHit(position + normal * EdgeProbe, 0f, normal * (-2f * EdgeProbe), out RaycastHit hit) && Vector3.Dot(hit.normal, normal) > 0.5f;

    private struct Splash
    {
        public PaintStroke Stroke;
        public PaintHit Source;
        public Vector4 Edges01, Edges23; // 벽 끝 직선 네 개. 직선마다 (바깥쪽 각도, 거리 m)
        public float OverhangSpeed; // m/s. 벽 끝을 넘어간 부분이 뒤로 가는 속도
        public Matrix4x4 Matrix;
        public float Age; // 초
        public float Duration; // 초
        public float CrownHeight; // m
        public float Lean; // 앞쪽이 더 높아지는 정도
        public float Size; // m. 부딪힌 덩어리 반지름
        public bool IsVisible;
        public bool IsDroplet;
        public bool IsSpread;
        public bool HasOverhang;
        public bool IsBroken;
    }
}
