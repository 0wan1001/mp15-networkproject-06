using UnityEngine;

/// <summary>
/// 튀어서 떨어지는 작은 방울들. 자국을 남기는 방울만 충돌을 검사하고, 나머지는 눈에만 보인다. PaintManager가 쓴다.
/// </summary>
public class PaintDroplets
{
    private readonly PaintManager _manager;
    private readonly PaintInstancer _instancer;
    private readonly Droplet[] _droplets;

    public PaintDroplets(PaintManager manager, Mesh mesh, Material material)
    {
        _manager = manager;
        _instancer = new PaintInstancer(mesh, material, "_LiquidColor", "_LiquidA");
        _droplets = new Droplet[manager.Settings.Optimization.MaxDroplets];
    }

    /// <summary>살아 있는 방울 수</summary>
    public int Count { get; private set; }

    /// <summary>담을 수 있는 방울 수</summary>
    public int Capacity => _droplets.Length;

    /// <summary>방울 하나를 만든다. size는 반지름(m)이다. 가득 차면 만들지 않는다.</summary>
    public void Add(Vector3 position, Vector3 velocity, float size, in PaintHit source, bool leavesPaint, int seed)
    {
        if (Count == _droplets.Length) return;
        _droplets[Count++] = new Droplet
        {
            Position = position, Velocity = velocity, Size = size, Color = source.Color,
            PlayerNumber = source.PlayerNumber, LeavesPaint = leavesPaint, Seed = seed,
        };
    }

    /// <summary>부딪힌 곳에서 사방으로 튀긴다.</summary>
    public void Burst(in PaintHit hit, float radius, float strength, bool isVisible)
    {
        PaintSettings.DropletSettings settings = _manager.Settings.Droplet;
        var random = new PaintRandom(hit.Seed ^ 0x5bd1e995);
        int count = Mathf.RoundToInt(settings.Count * Mathf.Clamp(strength, 0.3f, 2f));
        Vector3 slide = Vector3.ProjectOnPlane(hit.Velocity, hit.Normal);

        for (int i = 0; i < count; i++)
        {
            Vector3 outward = random.OnPlane(hit.Normal);
            float size = hit.Size * Mathf.Lerp(settings.MinSize, settings.MaxSize, Mathf.Pow(random.Range(0f, 1f), 2f));
            float speed = random.Range(settings.MinSpeed, settings.MaxSpeed) * Mathf.Sqrt(strength);
            float lift = random.Range(0.5f, 1.5f) * Mathf.Lerp(0.6f, 1f, hit.Normal.y);
            bool leavesPaint = random.Range(0f, 1f) < settings.PaintChance;
            int seed = random.NextSeed();

            // 품질을 낮춰도 자국을 남기는 방울은 줄이지 않는다.
            if (!leavesPaint && (!isVisible || random.Range(0f, 1f) > _manager.Settings.Optimization.EffectQuality)) continue;
            Vector3 position = hit.Position + outward * (radius * random.Range(0.25f, 0.6f)) + hit.Normal * (size + 0.03f);
            Add(position, (outward + hit.Normal * lift).normalized * speed + slide * 0.22f, size, hit, leavesPaint, seed);
        }
    }

    /// <summary>시간을 보내고 그린다.</summary>
    public void Update(float deltaTime)
    {
        PaintSettings.DropletSettings settings = _manager.Settings.Droplet;
        float gravity = _manager.DropletGravity;

        for (int i = Count - 1; i >= 0; i--)
        {
            ref Droplet droplet = ref _droplets[i];
            droplet.Age += deltaTime;
            droplet.Velocity += Vector3.down * (gravity * deltaTime);
            Vector3 step = droplet.Velocity * deltaTime;

            bool isGone = droplet.Age > settings.Lifetime * (droplet.LeavesPaint ? 2f : 1f);
            if (droplet.LeavesPaint && _manager.TryHit(droplet.Position, 0f, step, out RaycastHit hit))
            {
                _manager.SplatDroplet(new PaintHit(hit.point, hit.normal, droplet.Velocity, droplet.Size, droplet.Color,
                    droplet.PlayerNumber, droplet.Seed, PaintManager.IsPaintable(hit.collider)));
                isGone = true;
            }
            if (isGone)
            {
                _droplets[i] = _droplets[--Count];
                continue;
            }

            droplet.Position += step;
            float speed = droplet.Velocity.magnitude;
            // 사라지기 직전에 작아져서 갑자기 없어져 보이지 않는다.
            float fade = droplet.LeavesPaint ? 1f : Mathf.Clamp01((settings.Lifetime - droplet.Age) * 5f);
            Quaternion rotation = speed > 0.01f ? Quaternion.LookRotation(droplet.Velocity) : Quaternion.identity;
            _instancer.Add(Matrix4x4.TRS(droplet.Position, rotation, Vector3.one * (droplet.Size * fade)), droplet.Color.linear,
                new Vector4(1f + Mathf.Min(speed * 0.06f, 0.8f), Mathf.Min(speed * 0.1f, 0.9f), 0.08f, droplet.Age * 18f + droplet.Seed % 63));
        }
        _instancer.Draw();
    }

    /// <summary>모두 없앤다.</summary>
    public void Clear() => Count = 0;

    private struct Droplet
    {
        public Vector3 Position;
        public Vector3 Velocity; // m/s
        public Color Color;
        public float Size; // m
        public float Age; // 초
        public int Seed;
        public byte PlayerNumber;
        public bool LeavesPaint;
    }
}
