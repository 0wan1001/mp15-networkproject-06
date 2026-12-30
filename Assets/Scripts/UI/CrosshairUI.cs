using UnityEngine;
using UnityEngine.UI;

/// <summary>마우스 자리에 조준점을 보여 준다. 사거리보다 멀리 겨누면 빨간색이 된다.</summary>
public class CrosshairUI : MonoBehaviour
{
    [Tooltip("조준점 그림")]
    [SerializeField] private Image _image;

    [Tooltip("사거리 안일 때 그림")]
    [SerializeField] private Sprite _inRangeSprite;

    [Tooltip("사거리 밖일 때 그림")]
    [SerializeField] private Sprite _outOfRangeSprite;

    private PlayerAttack _attack;
    private PlayerMovement _movement;
    private PlayerInputHandler _inputHandler;

    /// <summary>조준하는 캐릭터를 정한다. GameHudUI가 부른다.</summary>
    public void SetPlayer(PlayerAttack attack)
    {
        _attack = attack;
        _movement = attack.GetComponent<PlayerMovement>();
        _inputHandler = attack.GetComponent<PlayerInputHandler>();
    }

    private void OnEnable() => Cursor.visible = false;

    // 결과창이 뜨거나 게임에서 나가면 화살표를 돌려놓는다.
    private void OnDisable() => Cursor.visible = true;

    private void LateUpdate()
    {
        if (_attack == null) return;
        transform.position = _inputHandler.MousePosition;
        _image.sprite = IsInRange() ? _inRangeSprite : _outOfRangeSprite;
    }

    private bool IsInRange()
    {
        Vector3 offset = _movement.AimPoint - _attack.transform.position;
        offset.y = 0f;
        return offset.magnitude <= _attack.AttackRange;
    }
}
