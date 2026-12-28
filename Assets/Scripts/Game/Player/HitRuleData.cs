using UnityEngine;

/// <summary>
/// 피격 게이지와 기절 규칙을 담는 데이터 에셋. 모든 캐릭터가 같은 값을 쓴다.
/// 수치는 Docs/Design/06-캐릭터-구조.md를 따른다.
/// </summary>
[CreateAssetMenu(fileName = "HitRule", menuName = "Game/Hit Rule Data")]
public class HitRuleData : ScriptableObject
{
    [Tooltip("이만큼 맞으면 기절한다 (칸, 1~10)")]
    [Range(1, 10)]
    [SerializeField] private int _maxGauge = 3;

    [Tooltip("기절 시간 (초, 0~10)")]
    [Range(0f, 10f)]
    [SerializeField] private float _stunDuration = 3f;

    [Tooltip("맞은 직후와 기절에서 깨어난 직후의 무적 시간 (초, 0~2)")]
    [Range(0f, 2f)]
    [SerializeField] private float _invincibleDuration = 0.2f;

    /// <summary>기절하는 칸 수</summary>
    public int MaxGauge => _maxGauge;

    /// <summary>기절 시간 (초)</summary>
    public float StunDuration => _stunDuration;

    /// <summary>무적 시간 (초)</summary>
    public float InvincibleDuration => _invincibleDuration;
}
