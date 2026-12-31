using UnityEngine;

/// <summary>
/// 담 넘기 규칙을 담는 데이터 에셋. 모든 캐릭터가 같은 값을 쓴다.
/// </summary>
[CreateAssetMenu(fileName = "VaultRule", menuName = "Game/Vault Rule Data")]
public class VaultRuleData : ScriptableObject
{
    [Tooltip("담을 넘는 데 걸리는 시간 (초, 0.3~2)")]
    [Range(0.3f, 2f)]
    [SerializeField] private float _duration = 0.8f;

    [Tooltip("몸 앞으로 이 거리 안에 담이 있으면 넘을 수 있다 (m, 0.1~2)")]
    [Range(0.1f, 2f)]
    [SerializeField] private float _reach = 0.6f;

    [Tooltip("다른 사람 화면에서 모션을 늦게 트는 시간. 위치가 늦게 도착하는 만큼 맞춘다 (초, 0~0.5)")]
    [Range(0f, 0.5f)]
    [SerializeField] private float _remoteMotionDelay = 0.2f;

    /// <summary>넘는 시간 (초)</summary>
    public float Duration => _duration;

    /// <summary>담을 찾는 거리 (m)</summary>
    public float Reach => _reach;

    /// <summary>다른 사람 화면에서 모션을 늦게 트는 시간 (초)</summary>
    public float RemoteMotionDelay => _remoteMotionDelay;
}
