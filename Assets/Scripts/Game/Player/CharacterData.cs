using UnityEngine;

/// <summary>
/// 캐릭터 한 명의 능력치를 담는 데이터 에셋. 플레이어 스크립트가 읽기만 한다.
/// 수치는 Docs/Design/06-캐릭터-구조.md를 따른다.
/// </summary>
[CreateAssetMenu(fileName = "Character_", menuName = "Game/Character Data")]
public class CharacterData : ScriptableObject
{
    [Tooltip("이동 속도 (m/s, 0~20)")]
    [Range(0f, 20f)]
    [SerializeField] private float _moveSpeed = 5.6f;

    [Header("기본 공격")]
    [Tooltip("한 발이 칠하는 반지름 (m, 0.1~5)")]
    [Range(0.1f, 5f)]
    [SerializeField] private float _paintRadius = 0.9f;

    [Tooltip("발사 간격 (초, 0.05~2). 작을수록 빨리 쏜다")]
    [Range(0.05f, 2f)]
    [SerializeField] private float _fireInterval = 0.3f;

    [Tooltip("총알이 날아가는 거리 (m, 1~30)")]
    [Range(1f, 30f)]
    [SerializeField] private float _attackRange = 10f;

    [Tooltip("총알 속도 (m/s, 1~50)")]
    [Range(1f, 50f)]
    [SerializeField] private float _bulletSpeed = 20f;

    [Header("장전")]
    [Tooltip("가득 찼을 때 총알 수 (발, 1~100)")]
    [Range(1, 100)]
    [SerializeField] private int _maxAmmo = 18;

    [Tooltip("장전 시간 (초, 0.1~5)")]
    [Range(0.1f, 5f)]
    [SerializeField] private float _reloadDuration = 1.3f;

    /// <summary>이동 속도 (m/s)</summary>
    public float MoveSpeed => _moveSpeed;

    /// <summary>한 발이 칠하는 반지름 (m)</summary>
    public float PaintRadius => _paintRadius;

    /// <summary>발사 간격 (초)</summary>
    public float FireInterval => _fireInterval;

    /// <summary>총알이 날아가는 거리 (m)</summary>
    public float AttackRange => _attackRange;

    /// <summary>총알 속도 (m/s)</summary>
    public float BulletSpeed => _bulletSpeed;

    /// <summary>가득 찼을 때 총알 수 (발)</summary>
    public int MaxAmmo => _maxAmmo;

    /// <summary>장전 시간 (초)</summary>
    public float ReloadDuration => _reloadDuration;
}
