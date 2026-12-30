using UnityEngine;

/// <summary>
/// 수풀 숨기 규칙을 담는 데이터 에셋. 모든 캐릭터가 같은 값을 쓴다.
/// 수치는 Docs/Design/09-네트워크-동기화-명세.md를 따른다.
/// </summary>
[CreateAssetMenu(fileName = "BushRule", menuName = "Game/Bush Rule Data")]
public class BushRuleData : ScriptableObject
{
    [Tooltip("수풀 안에서 쏘거나 맞았을 때 적에게 보이는 시간 (초, 0~5)")]
    [Range(0f, 5f)]
    [SerializeField] private float _revealDuration = 1f;

    [Tooltip("수풀 영역 밖으로 이만큼 벗어나도 숨은 것으로 본다 (m, 0~1). 잎 끝이 영역 밖으로 0.3~0.4m 나와 있다")]
    [Range(0f, 1f)]
    [SerializeField] private float _edgeMargin = 0.4f;

    /// <summary>쏘거나 맞은 뒤 보이는 시간 (초)</summary>
    public float RevealDuration => _revealDuration;

    /// <summary>수풀 가장자리 여유 (m)</summary>
    public float EdgeMargin => _edgeMargin;
}
