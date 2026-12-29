using UnityEngine;

/// <summary>
/// 무적인 동안 캐릭터를 깜빡이게 한다. 보여 주기만 하고 판정에는 영향이 없다.
/// </summary>
[RequireComponent(typeof(PlayerHitState))]
public class PlayerBlink : MonoBehaviour
{
    [Tooltip("깜빡일 캐릭터 모습이 들어 있는 오브젝트")]
    [SerializeField] private Transform _model;

    [Tooltip("켜지고 꺼지는 간격 (초, 0.05~0.5)")]
    [Range(0.05f, 0.5f)]
    [SerializeField] private float _interval = 0.1f;

    private PlayerHitState _hitState;
    private Renderer[] _renderers;
    // 무적이 된 뒤 지난 시간 (초)
    private float _elapsed;
    private bool _isVisible = true;

    private void Awake()
    {
        _hitState = GetComponent<PlayerHitState>();
        _renderers = _model.GetComponentsInChildren<Renderer>();
    }

    private void Update()
    {
        if (!_hitState.IsInvincible)
        {
            _elapsed = 0f;
            SetVisible(true);
            return;
        }

        // 맞자마자 티가 나게 꺼진 상태부터 시작한다.
        SetVisible((int)(_elapsed / _interval) % 2 == 1);
        _elapsed += Time.deltaTime;
    }

    private void SetVisible(bool isVisible)
    {
        if (_isVisible == isVisible) return;
        _isVisible = isVisible;
        foreach (Renderer part in _renderers) part.enabled = isVisible;
    }
}
