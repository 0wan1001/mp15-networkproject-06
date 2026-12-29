using UnityEngine;

/// <summary>
/// 비스듬히 위에서 내 캐릭터를 따라다니는 카메라. 메인 카메라에 붙인다.
/// </summary>
public class TopDownCamera : MonoBehaviour
{
    [Tooltip("내려다보는 각도 (도, 30~90). 90이면 바로 위")]
    [Range(30f, 90f)]
    [SerializeField] private float _pitch = 60f;

    [Tooltip("캐릭터와의 거리 (m, 5~60)")]
    [Range(5f, 60f)]
    [SerializeField] private float _distance = 44f;

    private Transform _target;

    /// <summary>따라갈 대상을 정한다. 내 캐릭터가 생길 때 PlayerMovement가 부른다.</summary>
    public void SetTarget(Transform target) => _target = target;

    // 캐릭터가 Update에서 움직인 다음에 따라가야 화면이 떨리지 않는다.
    private void LateUpdate()
    {
        if (_target == null) return;

        transform.rotation = Quaternion.Euler(_pitch, 0f, 0f);
        transform.position = _target.position - transform.forward * _distance;
    }
}
