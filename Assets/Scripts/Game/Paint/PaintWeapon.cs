using System;
using UnityEngine;

/// <summary>
/// 총구에서 페인트를 쏜다. 입력은 받지 않고, 플레이어 쪽에서 부른다.
/// </summary>
public class PaintWeapon : MonoBehaviour
{
    [Tooltip("페인트를 관리하는 오브젝트")]
    [SerializeField] private PaintManager _manager;

    [Tooltip("페인트가 나가는 곳")]
    [SerializeField] private Transform _muzzle;

    [Tooltip("몸 가운데. 여기서 총구까지 막혀 있으면 벽을 뚫지 않고 그 자리에서 터진다")]
    [SerializeField] private Transform _body;

    private float _nextShotTime; // 초

    /// <summary>쏠 때마다 총구 위치와 방향을 알린다. 반동, 카메라 흔들림, 소리를 여기에 연결한다.</summary>
    public event Action<Vector3, Vector3> OnFired;

    /// <summary>페인트 색</summary>
    public Color Color { get; set; } = Color.white;

    /// <summary>플레이어 번호 (1~4)</summary>
    public byte PlayerNumber { get; set; } = 1;

    /// <summary>덩어리 크기 배율</summary>
    public float SizeScale { get; set; } = 1f;

    /// <summary>속도 배율</summary>
    public float SpeedScale { get; set; } = 1f;

    /// <summary>발사 간격이 지났으면 target에 떨어지도록 쏜다. 누르고 있는 동안 매 프레임 불러도 된다.</summary>
    public bool TryFireAt(Vector3 target)
    {
        if (Time.time < _nextShotTime) return false;
        PaintSettings.ShootingSettings shooting = _manager.Settings.Shooting;
        _nextShotTime = Time.time + shooting.FireInterval;

        float speed = shooting.Speed * SpeedScale;
        Vector3 direction = GetAimDirection(target - _muzzle.position, speed, shooting.Gravity);
        Fire(Spread(direction, shooting.SpreadAngle) * speed, shooting.Size * SizeScale);
        return true;
    }

    /// <summary>힘(0~1)을 모아 쏜다. 힘이 클수록 빠르고 크다. angle은 위로 쏘는 각도(도)다.</summary>
    public void FireCharged(float power, float angle)
    {
        PaintSettings.ShootingSettings shooting = _manager.Settings.Shooting;
        _nextShotTime = Time.time + shooting.FireInterval;
        Vector3 direction = Quaternion.AngleAxis(-angle, _body.right) * _body.forward;
        Fire(direction * (shooting.Speed * SpeedScale * Mathf.Lerp(0.3f, 1.25f, power)), shooting.Size * SizeScale * Mathf.Lerp(0.7f, 1.7f, power));
    }

    private void Fire(Vector3 velocity, float size)
    {
        Vector3 toMuzzle = _muzzle.position - _body.position;
        int seed = UnityEngine.Random.Range(1, int.MaxValue);
        if (_manager.TryHit(_body.position, size * 0.6f, toMuzzle, out RaycastHit hit))
        {
            _manager.Splat(new PaintHit(hit.point, hit.normal, velocity, size, Color, PlayerNumber, seed, PaintManager.IsPaintable(hit.collider)));
        }
        else
        {
            _manager.Launch(_muzzle.position, velocity, size, Color, PlayerNumber, seed);
        }
        OnFired?.Invoke(_muzzle.position, velocity.normalized);
    }

    // 떨어지는 것까지 계산해 target에 맞는 낮은 각도를 찾는다. 닿지 않으면 가장 멀리 가는 45도로 쏜다.
    private static Vector3 GetAimDirection(Vector3 offset, float speed, float gravity)
    {
        var flat = new Vector3(offset.x, 0f, offset.z);
        float distance = flat.magnitude;
        if (distance < 0.05f || gravity < 0.01f) return offset.normalized;

        float square = speed * speed;
        float inside = square * square - gravity * (gravity * distance * distance + 2f * offset.y * square);
        float slope = inside < 0f ? 1f : (square - Mathf.Sqrt(inside)) / (gravity * distance);
        return (flat / distance + Vector3.up * slope).normalized;
    }

    private static Vector3 Spread(Vector3 direction, float angle)
    {
        Vector2 offset = UnityEngine.Random.insideUnitCircle * Mathf.Tan(angle * Mathf.Deg2Rad);
        Quaternion rotation = Quaternion.LookRotation(direction);
        return (direction + rotation * new Vector3(offset.x, offset.y, 0f)).normalized;
    }
}
