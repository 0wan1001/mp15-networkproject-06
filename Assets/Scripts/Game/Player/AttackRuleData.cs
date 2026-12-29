using UnityEngine;

/// <summary>
/// 기본 공격 판정 규칙을 담는 데이터 에셋. 모든 캐릭터가 같은 값을 쓴다.
/// 수치는 Docs/Design/08-페인트-명세.md를 따른다.
/// </summary>
[CreateAssetMenu(fileName = "AttackRule", menuName = "Game/Attack Rule Data")]
public class AttackRuleData : ScriptableObject
{
    [Tooltip("총알 굵기. 맞았는지 볼 때 쓰는 반지름 (m, 0.05~1)")]
    [Range(0.05f, 1f)]
    [SerializeField] private float _bulletRadius = 0.2f;

    [Tooltip("쏜 사람이 보낸 위치와 호스트가 아는 위치의 허용 차이 (m, 0.5~5). 넘으면 발사를 거절한다")]
    [Range(0.5f, 5f)]
    [SerializeField] private float _maxPositionError = 2f;

    [Tooltip("총알이 나가는 높이 (발바닥 기준, m, 0.1~1.3). 넘을 수 있는 담(1.4m)보다 낮아야 담에 막힌다")]
    [Range(0.1f, 1.3f)]
    [SerializeField] private float _fireHeight = 1f;

    [Tooltip("총알이 가장 높이 올라가는 높이 (발바닥 기준, m, 1.3~1.55). 더 높으면 넘을 수 있는 담(1.4m) 위로 지나간다")]
    [Range(1.3f, 1.55f)]
    [SerializeField] private float _peakHeight = 1.5f;

    [Tooltip("발사 간격보다 이만큼 일찍 온 요청까지 받아 준다 (초, 0~0.3). 인터넷 지연이 흔들려도 총알이 거절되지 않게 한다")]
    [Range(0f, 0.3f)]
    [SerializeField] private float _fireTimeTolerance = 0.1f;

    /// <summary>총알 반지름 (m)</summary>
    public float BulletRadius => _bulletRadius;

    /// <summary>위치 허용 차이 (m)</summary>
    public float MaxPositionError => _maxPositionError;

    /// <summary>총알이 나가는 높이 (발바닥 기준, m)</summary>
    public float FireHeight => _fireHeight;

    /// <summary>총알이 가장 높이 올라가는 높이 (발바닥 기준, m)</summary>
    public float PeakHeight => _peakHeight;

    /// <summary>발사 시간 여유 (초)</summary>
    public float FireTimeTolerance => _fireTimeTolerance;
}
