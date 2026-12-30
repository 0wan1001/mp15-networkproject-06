using UnityEngine;
using UnityEngine.UI;

/// <summary>내 총알 수와 장전 진행을 보여 준다. 값은 PlayerAttack에서 읽기만 한다.</summary>
public class AmmoUI : MonoBehaviour
{
    [Tooltip("지금 총알 수 글자")]
    [SerializeField] private Text _ammoText;

    [Tooltip("가득 찼을 때 총알 수 글자")]
    [SerializeField] private Text _maxAmmoText;

    [Tooltip("남은 총알 막대. Image Type은 Filled로 둔다")]
    [SerializeField] private Image _bar;

    private PlayerAttack _attack;
    private int _shownAmmo;
    private bool _wasReloading;
    // 내 화면에서 장전이 시작된 시각 (초)
    private float _reloadStartTime;

    /// <summary>보여 줄 캐릭터를 정한다. GameHudUI가 부른다.</summary>
    public void SetPlayer(PlayerAttack attack)
    {
        _attack = attack;
        _maxAmmoText.text = $"/ {attack.MaxAmmo}";
        ShowAmmo();
    }

    private void Update()
    {
        if (_attack == null) return;
        // 글자는 바뀔 때만 새로 만든다.
        if (_shownAmmo != _attack.Ammo) ShowAmmo();
        UpdateBar();
    }

    private void ShowAmmo()
    {
        _shownAmmo = _attack.Ammo;
        _ammoText.text = _shownAmmo.ToString();
    }

    private void UpdateBar()
    {
        bool isReloading = _attack.IsReloading;
        if (isReloading && !_wasReloading) _reloadStartTime = Time.time;
        _wasReloading = isReloading;

        _bar.fillAmount = isReloading
            ? (Time.time - _reloadStartTime) / _attack.ReloadDuration
            : (float)_attack.Ammo / _attack.MaxAmmo;
    }
}
