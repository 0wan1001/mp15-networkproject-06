using UnityEngine;

/// <summary>
/// 날아가는 페인트 덩어리들. 포물선으로 움직이며 늘어나고 출렁이고 방울을 떨어뜨린다. PaintManager가 쓴다.
/// </summary>
public class PaintProjectiles
{
    private readonly PaintManager _manager;
    private readonly PaintInstancer _instancer;
    private readonly Projectile[] _projectiles;

    public PaintProjectiles(PaintManager manager, Mesh mesh, Material material)
    {
        _manager = manager;
        _instancer = new PaintInstancer(mesh, material, "_LiquidColor", "_LiquidA");
        _projectiles = new Projectile[manager.Settings.Optimization.MaxProjectiles];
    }

    /// <summary>날아가는 덩어리 수</summary>
    public int Count { get; private set; }

    /// <summary>담을 수 있는 덩어리 수</summary>
    public int Capacity => _projectiles.Length;

    /// <summary>덩어리를 하나 날린다. source에는 위치, 속도, 크기, 색, 주인, 씨앗이 들어 있다. 가득 차면 false.</summary>
    public bool Add(in PaintHit source)
    {
        if (Count == _projectiles.Length) return false;
        _projectiles[Count++] = new Projectile { Source = source, Position = source.Position, Velocity = source.Velocity };
        return true;
    }

    /// <summary>시간을 보내고, 부딪힌 것은 터뜨리고, 나머지를 그린다.</summary>
    public void Update(float deltaTime)
    {
        PaintSettings.ShootingSettings shooting = _manager.Settings.Shooting;
        PaintSettings.ProjectileSettings settings = _manager.Settings.Projectile;
        for (int i = Count - 1; i >= 0; i--)
        {
            ref Projectile projectile = ref _projectiles[i];
            projectile.Age += deltaTime;
            projectile.Velocity += Vector3.down * (shooting.Gravity * deltaTime);
            if (projectile.Travelled > shooting.MaxDistance)
            {
                float drag = Mathf.Exp(-6f * deltaTime);
                projectile.Velocity = Vector3.Scale(projectile.Velocity, new Vector3(drag, 1f, drag));
            }

            Vector3 step = projectile.Velocity * deltaTime;
            float size = projectile.Source.Size;
            if (_manager.TryHit(projectile.Position, size * 0.6f, step, out RaycastHit hit))
            {
                Vector3 center = projectile.Position + step.normalized * hit.distance;
                PaintHit source = projectile.Source;
                Vector3 velocity = projectile.Velocity;
                _projectiles[i] = _projectiles[--Count];
                _manager.Splat(new PaintHit(hit.point, FindSurfaceNormal(hit, center, size), velocity, size, source.Color,
                    source.PlayerNumber, source.Seed, PaintManager.IsPaintable(hit.collider)));
                continue;
            }
            if (projectile.Age > shooting.Lifetime)
            {
                _projectiles[i] = _projectiles[--Count];
                continue;
            }

            projectile.Position += step;
            projectile.Travelled += step.magnitude;
            if (_manager.Settings.Droplet.IsEnabled) DropTrail(ref projectile, settings, deltaTime);
            Draw(projectile, settings);
        }
        _instancer.Draw();
    }

    /// <summary>모두 없앤다.</summary>
    public void Clear() => Count = 0;

    // 굵은 공이 모서리에 닿으면 방향이 비스듬하게 나와서, 가는 선으로 실제 면을 다시 찾는다.
    private static Vector3 FindSurfaceNormal(in RaycastHit hit, Vector3 center, float size)
    {
        Vector3 inside = hit.point - hit.normal * 0.01f;
        var ray = new Ray(center, inside - center);
        return hit.collider.Raycast(ray, out RaycastHit surface, size * 2f) ? surface.normal : hit.normal;
    }

    private void DropTrail(ref Projectile projectile, PaintSettings.ProjectileSettings settings, float deltaTime)
    {
        projectile.TrailDrops += settings.TrailDrops * _manager.Settings.Optimization.EffectQuality * deltaTime;
        while (projectile.TrailDrops >= 1f)
        {
            projectile.TrailDrops -= 1f;
            var random = new PaintRandom(projectile.Source.Seed + (int)(projectile.Age * 1000f) + (int)(projectile.TrailDrops * 77f));
            float size = projectile.Source.Size;
            Vector3 back = projectile.Velocity.normalized * (size * random.Range(0.8f, 2.6f));
            Vector3 spread = random.OnPlane(projectile.Velocity.normalized) * random.Range(0.1f, 0.8f);
            _manager.Droplets.Add(projectile.Position - back, projectile.Velocity * random.Range(0.6f, 0.9f) + spread,
                size * random.Range(0.1f, 0.26f), projectile.Source, false, random.NextSeed());
        }
    }

    private void Draw(in Projectile projectile, PaintSettings.ProjectileSettings settings)
    {
        float speed = projectile.Velocity.magnitude;
        // 총구를 떠난 직후에 확 늘어났다가 출렁이며 돌아온다.
        float launch = Mathf.Exp(-12f * projectile.Age);
        float wobble = Mathf.Exp(-4f * projectile.Age) * settings.WobbleStrength;
        float stretch = 1f + settings.Stretch * speed / 40f + 0.6f * launch
            + wobble * 0.7f * Mathf.Sin(projectile.Age * settings.WobbleSpeed);
        float phase = projectile.Age * settings.WobbleSpeed * 0.6f + projectile.Source.Seed % 63;
        Matrix4x4 matrix = Matrix4x4.TRS(projectile.Position, Quaternion.LookRotation(projectile.Velocity), Vector3.one * projectile.Source.Size);
        _instancer.Add(matrix, projectile.Source.Color.linear, new Vector4(Mathf.Max(stretch, 0.6f),
            settings.TailLength * Mathf.Clamp01(speed / 20f), settings.Deformation + wobble * 0.5f, phase));
    }

    private struct Projectile
    {
        public PaintHit Source;
        public Vector3 Position;
        public Vector3 Velocity; // m/s
        public float Age; // 초
        public float Travelled; // m
        public float TrailDrops; // 다음 방울까지 쌓인 양
    }
}
