using UnityEngine;
using UnityEngine.UI;

/// <summary>내 피격 게이지와 기절 안내를 보여 준다. 값은 PlayerHitState에서 읽기만 한다.</summary>
public class HitGaugeUI : MonoBehaviour
{
    [Tooltip("피격 게이지 그림")]
    [SerializeField] private Image _gauge;

    [Tooltip("0칸부터 3칸까지 순서대로 넣은 그림")]
    [SerializeField] private Sprite[] _gaugeSprites;

    [Tooltip("기절했을 때만 켜는 안내 글자")]
    [SerializeField] private GameObject _stunNotice;

    private PlayerHitState _hitState;

    /// <summary>보여 줄 캐릭터를 정한다. GameHudUI가 부른다.</summary>
    public void SetPlayer(PlayerHitState hitState) => _hitState = hitState;

    private void Update()
    {
        if (_hitState == null) return;

        _gauge.sprite = _gaugeSprites[_hitState.ShownGauge];
        _stunNotice.SetActive(_hitState.IsStunned);
    }
}
