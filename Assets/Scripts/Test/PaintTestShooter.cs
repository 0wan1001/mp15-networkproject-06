using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 테스트 씬에서 혼자 움직이며 페인트를 쏘아 본다. WASD로 움직이고, 마우스 쪽을 보고,
/// 왼쪽 클릭으로 조준한 곳에 쏘거나 스페이스바로 힘을 모아 쏜다.
/// </summary>
[RequireComponent(typeof(CharacterController), typeof(PaintWeapon))]
public class PaintTestShooter : MonoBehaviour
{
    private const float AimDistance = 200f; // m

    [Header("연결")]
    [Tooltip("숫자키 1, 2, 3으로 고르는 능력치. 속도와 크기를 비교하기 위해 여러 개를 넣는다")]
    [SerializeField] private CharacterData[] _characters;

    [Tooltip("따라다니는 카메라. 마우스 조준에도 쓴다")]
    [SerializeField] private Camera _camera;

    [Tooltip("시험용 창. 창 위를 클릭하면 쏘지 않는다")]
    [SerializeField] private PaintTestPanel _panel;

    [Header("UI")]
    [Tooltip("색 고르기 창")]
    [SerializeField] private PaintTestColorPanel _colorPanel;

    [Tooltip("힘 게이지에서 차오르는 막대. 가로 길이가 힘이다")]
    [SerializeField] private Image _powerFill;

    [Tooltip("힘을 숫자로 보여 주는 글자")]
    [SerializeField] private Text _powerText;

    [Tooltip("지금 고른 능력치를 보여 주는 글자")]
    [SerializeField] private Text _characterText;

    [Header("힘 모으기")]
    [Tooltip("힘이 가득 찰 때까지 누르는 시간 (초, 0.1~5)")]
    [Range(0.1f, 5f)]
    [SerializeField] private float _chargeDuration = 1f;

    [Tooltip("위로 쏘는 각도 (도, 0~80)")]
    [Range(0f, 80f)]
    [SerializeField] private float _launchAngle = 15f;

    private CharacterController _controller;
    private PaintWeapon _weapon;
    private CharacterData _character;
    private bool _isCharging;
    private float _power; // 0~1

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _weapon = GetComponent<PaintWeapon>();
        _colorPanel.Initialize();
        _camera.GetComponent<TopDownCamera>().SetTarget(transform);
        SelectCharacter(0);
        ShowPower(0f);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keyboard == null || mouse == null) return;

        if (keyboard.tabKey.wasPressedThisFrame)
        {
            _colorPanel.Toggle();
            CancelCharge();
        }
        // 색을 고르는 동안에는 이동, 조준, 발사를 모두 막는다.
        if (_colorPanel.IsOpen) return;

        if (keyboard.digit1Key.wasPressedThisFrame) SelectCharacter(0);
        if (keyboard.digit2Key.wasPressedThisFrame) SelectCharacter(1);
        if (keyboard.digit3Key.wasPressedThisFrame) SelectCharacter(2);
        _weapon.Color = _colorPanel.SelectedColor;
        _weapon.SpeedScale = _character.BulletSpeed / _characters[0].BulletSpeed * _panel.SpeedScale;
        _weapon.SizeScale = _character.PaintRadius / _characters[0].PaintRadius * _panel.SizeScale;

        Move(keyboard);
        Vector2 mousePosition = mouse.position.ReadValue();
        Vector3 target = FindTarget(mousePosition);
        LookAt(target);
        if (mouse.leftButton.isPressed && !_panel.Contains(mousePosition)) _weapon.TryFireAt(target);
        UpdateCharge(keyboard);
    }

    private void SelectCharacter(int index)
    {
        _character = _characters[index];
        _characterText.text = $"능력치 {index + 1}: 속도 {_character.BulletSpeed} m/s, 크기 {_character.PaintRadius} m";
    }

    private void Move(Keyboard keyboard)
    {
        var input = new Vector3(
            keyboard.dKey.ReadValue() - keyboard.aKey.ReadValue(), 0f,
            keyboard.wKey.ReadValue() - keyboard.sKey.ReadValue());
        _controller.SimpleMove(input.normalized * _character.MoveSpeed);
    }

    // 마우스가 가리키는 벽이나 바닥을 찾는다. 아무것도 없으면 발밑 높이의 지점이다.
    private Vector3 FindTarget(Vector2 mousePosition)
    {
        Ray ray = _camera.ScreenPointToRay(mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, AimDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return hit.point;
        return new Plane(Vector3.up, transform.position).Raycast(ray, out float distance) ? ray.GetPoint(distance) : transform.position + transform.forward;
    }

    private void LookAt(Vector3 target)
    {
        Vector3 direction = target - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(direction);
    }

    private void UpdateCharge(Keyboard keyboard)
    {
        if (keyboard.spaceKey.wasPressedThisFrame)
        {
            _isCharging = true;
            _power = 0f;
        }
        if (!_isCharging) return;

        if (keyboard.spaceKey.isPressed)
        {
            ShowPower(Mathf.Min(_power + Time.unscaledDeltaTime / _chargeDuration, 1f));
            return;
        }

        // 게이지는 다음에 누를 때까지 쏜 힘에 멈춰 있는다.
        _isCharging = false;
        _weapon.FireCharged(_power, _launchAngle);
    }

    private void CancelCharge()
    {
        _isCharging = false;
        ShowPower(0f);
    }

    private void ShowPower(float power)
    {
        _power = power;
        _powerFill.rectTransform.anchorMax = new Vector2(power, 1f);
        _powerFill.color = Color.Lerp(Color.yellow, Color.red, power);
        _powerText.text = $"힘 {Mathf.RoundToInt(power * 100f)}%";
    }
}
