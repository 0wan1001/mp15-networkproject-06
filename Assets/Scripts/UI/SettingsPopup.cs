using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 환경 설정 팝업. 로비와 게임이 같이 쓰는 프리팹이다.
/// 바꾼 값과 되돌린 값은 적용을 눌러야 저장되고, 그냥 닫으면 버린다.
/// </summary>
public class SettingsPopup : MonoBehaviour
{
    private const int SoundTab = 0;
    private const int ScreenTab = 1;
    private const float DisabledAlpha = 0.35f; // 눌리지 않는 버튼의 진하기 (0~1)

    // 고를 수 있는 해상도 (픽셀). 모니터보다 큰 것은 빼고 보여 준다
    private static readonly Vector2Int[] CommonResolutions =
    {
        new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440), new(3840, 2160),
    };

    [Header("탭")]
    [Tooltip("왼쪽 탭 버튼 (소리, 화면, 플레이 순서)")]
    [SerializeField] private Button[] _tabButtons;

    [Tooltip("탭 버튼의 아이콘. 탭 버튼과 같은 순서")]
    [SerializeField] private Image[] _tabIcons;

    [Tooltip("탭 버튼의 글자. 탭 버튼과 같은 순서")]
    [SerializeField] private Text[] _tabLabels;

    [Tooltip("탭마다 보여 줄 내용. 탭 버튼과 같은 순서")]
    [SerializeField] private GameObject[] _pages;

    [Tooltip("고른 탭의 그림")]
    [SerializeField] private Sprite _selectedSprite;

    [Tooltip("고르지 않은 탭의 그림")]
    [SerializeField] private Sprite _normalSprite;

    [Tooltip("고른 탭의 아이콘과 글자 색")]
    [SerializeField] private Color _selectedColor;

    [Tooltip("고르지 않은 탭의 아이콘과 글자 색")]
    [SerializeField] private Color _normalColor;

    [Header("소리와 플레이 (슬라이더는 0~100)")]
    [Tooltip("마스터 볼륨 슬라이더")]
    [SerializeField] private Slider _masterSlider;

    [Tooltip("마스터 볼륨 숫자")]
    [SerializeField] private Text _masterText;

    [Tooltip("배경음 슬라이더")]
    [SerializeField] private Slider _bgmSlider;

    [Tooltip("배경음 숫자")]
    [SerializeField] private Text _bgmText;

    [Tooltip("효과음 슬라이더")]
    [SerializeField] private Slider _sfxSlider;

    [Tooltip("효과음 숫자")]
    [SerializeField] private Text _sfxText;

    [Tooltip("마우스 감도 슬라이더")]
    [SerializeField] private Slider _sensitivitySlider;

    [Tooltip("마우스 감도 숫자")]
    [SerializeField] private Text _sensitivityText;

    [Header("화면")]
    [Tooltip("한 단계 작은 해상도 버튼")]
    [SerializeField] private Button _resolutionPrevButton;

    [Tooltip("한 단계 큰 해상도 버튼")]
    [SerializeField] private Button _resolutionNextButton;

    [Tooltip("해상도 글자")]
    [SerializeField] private Text _resolutionText;

    [Tooltip("화면 모드를 바꾸는 버튼들 (왼쪽, 오른쪽). 모드가 둘뿐이라 하는 일이 같다")]
    [SerializeField] private Button[] _screenModeButtons;

    [Tooltip("화면 모드 글자")]
    [SerializeField] private Text _screenModeText;

    [Header("아래쪽")]
    [Tooltip("적용 버튼. 바뀐 값이 있을 때만 눌린다")]
    [SerializeField] private Button _applyButton;

    [Tooltip("이 탭만 되돌리기 버튼")]
    [SerializeField] private Button _resetTabButton;

    [Tooltip("전체 되돌리기 버튼. 확인창을 연다")]
    [SerializeField] private Button _resetAllButton;

    [Tooltip("왼쪽 아래 빨간 버튼. 게임에서는 게임 나가기, 대기실에서는 방 나가기, 로비에서는 로그아웃이다")]
    [SerializeField] private Button _exitButton;

    [Tooltip("팝업을 닫는 X 버튼")]
    [SerializeField] private Button _closeButton;

    [Header("전체 되돌리기 확인창")]
    [Tooltip("확인창")]
    [SerializeField] private GameObject _resetConfirm;

    [Tooltip("확인창의 되돌리기 버튼")]
    [SerializeField] private Button _resetConfirmButton;

    [Tooltip("확인창의 취소 버튼")]
    [SerializeField] private Button _resetCancelButton;

    private readonly List<Vector2Int> _resolutions = new();
    private UserSettingsData _saved;
    private UserSettingsData _current; // 화면에 보이는 값. 적용하기 전에는 저장된 값과 다를 수 있다
    private int _tab;

    /// <summary>왼쪽 아래 빨간 버튼을 눌렀을 때. 팝업을 연 화면이 듣고 확인창을 띄운다.</summary>
    public event Action OnExitClicked;

    /// <summary>팝업이 열려 있으면 true</summary>
    public bool IsOpen => gameObject.activeSelf;

    private void Awake()
    {
        for (int i = 0; i < _tabButtons.Length; i++)
        {
            int index = i;
            _tabButtons[i].onClick.AddListener(() => ShowTab(index));
        }
        _masterSlider.onValueChanged.AddListener(value => { _current.MasterVolume = (int)value; Refresh(); });
        _bgmSlider.onValueChanged.AddListener(value => { _current.BgmVolume = (int)value; Refresh(); });
        _sfxSlider.onValueChanged.AddListener(value => { _current.SfxVolume = (int)value; Refresh(); });
        _sensitivitySlider.onValueChanged.AddListener(value => { _current.Sensitivity = (int)value; Refresh(); });
        _resolutionPrevButton.onClick.AddListener(() => ChangeResolution(-1));
        _resolutionNextButton.onClick.AddListener(() => ChangeResolution(1));
        foreach (Button button in _screenModeButtons) button.onClick.AddListener(ToggleScreenMode);
        _applyButton.onClick.AddListener(Apply);
        _resetTabButton.onClick.AddListener(ResetTab);
        _resetAllButton.onClick.AddListener(OpenResetConfirm);
        _resetConfirmButton.onClick.AddListener(ResetAll);
        _resetCancelButton.onClick.AddListener(CloseResetConfirm);
        _exitButton.onClick.AddListener(() => OnExitClicked?.Invoke());
        _closeButton.onClick.AddListener(Close);
    }

    /// <summary>저장된 값을 불러와 첫 번째 탭으로 팝업을 연다.</summary>
    public void Open()
    {
        _saved = UserSettings.Load();
        _current = _saved;
        FillResolutions();
        CloseResetConfirm();
        // 아직 로그아웃이 없는 로비에서는 씬에서 꺼 두었다. 켜면 저절로 진하게 보인다.
        SetUsable(_exitButton, _exitButton.interactable);
        ShowTab(SoundTab);
        Refresh();
        gameObject.SetActive(true);
    }

    /// <summary>팝업을 닫는다. 적용하지 않은 값은 버린다.</summary>
    public void Close() => gameObject.SetActive(false);

    /// <summary>ESC를 눌렀을 때 부른다. 확인창이 열려 있으면 확인창만 닫고, 아니면 팝업을 닫는다.</summary>
    public void GoBack()
    {
        if (_resetConfirm.activeSelf) CloseResetConfirm();
        else Close();
    }

    private void ShowTab(int index)
    {
        _tab = index;
        for (int i = 0; i < _tabButtons.Length; i++)
        {
            bool isSelected = i == index;
            Color color = isSelected ? _selectedColor : _normalColor;
            _tabButtons[i].image.sprite = isSelected ? _selectedSprite : _normalSprite;
            _tabIcons[i].color = color;
            _tabLabels[i].color = color;
            _pages[i].SetActive(isSelected);
        }
    }

    // 모니터 크기와 지금 저장된 크기는 흔한 해상도가 아니어도 넣는다.
    private void FillResolutions()
    {
        Vector2Int monitor = UserSettings.Default.Resolution;
        _resolutions.Clear();
        foreach (Vector2Int resolution in CommonResolutions)
        {
            if (resolution.x <= monitor.x && resolution.y <= monitor.y) _resolutions.Add(resolution);
        }
        if (!_resolutions.Contains(monitor)) _resolutions.Add(monitor);
        if (!_resolutions.Contains(_saved.Resolution)) _resolutions.Add(_saved.Resolution);
        _resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
    }

    private void ChangeResolution(int step)
    {
        int index = _resolutions.IndexOf(_current.Resolution) + step;
        _current.Resolution = _resolutions[Mathf.Clamp(index, 0, _resolutions.Count - 1)];
        Refresh();
    }

    private void ToggleScreenMode()
    {
        _current.IsFullScreen = !_current.IsFullScreen;
        Refresh();
    }

    private void Apply()
    {
        UserSettings.Save(_current);
        _saved = _current;
        Refresh();
    }

    private void ResetTab()
    {
        UserSettingsData defaults = UserSettings.Default;
        if (_tab == SoundTab)
        {
            _current.MasterVolume = defaults.MasterVolume;
            _current.BgmVolume = defaults.BgmVolume;
            _current.SfxVolume = defaults.SfxVolume;
        }
        else if (_tab == ScreenTab)
        {
            _current.Resolution = defaults.Resolution;
            _current.IsFullScreen = defaults.IsFullScreen;
        }
        else
        {
            _current.Sensitivity = defaults.Sensitivity;
        }
        Refresh();
    }

    private void OpenResetConfirm()
    {
        _resetConfirm.SetActive(true);
        // 엔터키가 뒤쪽 버튼에 들어가지 않게 한다. 엔터키로 되돌리기도 된다.
        _resetConfirmButton.Select();
    }

    private void CloseResetConfirm() => _resetConfirm.SetActive(false);

    private void ResetAll()
    {
        _current = UserSettings.Default;
        CloseResetConfirm();
        Refresh();
    }

    private void Refresh()
    {
        ShowSlider(_masterSlider, _masterText, _current.MasterVolume);
        ShowSlider(_bgmSlider, _bgmText, _current.BgmVolume);
        ShowSlider(_sfxSlider, _sfxText, _current.SfxVolume);
        ShowSlider(_sensitivitySlider, _sensitivityText, _current.Sensitivity);
        _resolutionText.text = $"{_current.Resolution.x} × {_current.Resolution.y}";
        SetUsable(_resolutionPrevButton, _current.Resolution != _resolutions[0]);
        SetUsable(_resolutionNextButton, _current.Resolution != _resolutions[^1]);
        _screenModeText.text = _current.IsFullScreen ? "전체 화면" : "창 모드";
        SetUsable(_applyButton, !_current.Equals(_saved));
    }

    // 눌리지 않는 버튼은 글자와 아이콘까지 흐리게 보여 준다. 버튼마다 CanvasGroup이 붙어 있다.
    private static void SetUsable(Button button, bool isUsable)
    {
        button.interactable = isUsable;
        button.GetComponent<CanvasGroup>().alpha = isUsable ? 1f : DisabledAlpha;
    }

    private static void ShowSlider(Slider slider, Text text, int value)
    {
        slider.SetValueWithoutNotify(value);
        text.text = value.ToString();
    }
}
