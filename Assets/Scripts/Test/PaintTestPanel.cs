using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// 테스트 씬 왼쪽에 뜨는 시험용 창. 크기, 속도, 슬로우 모션, 조명을 바꾸고, 칠을 지우고, 성능 숫자를 보여 준다. F1로 숨긴다.
/// </summary>
public class PaintTestPanel : MonoBehaviour
{
    private const float RefreshInterval = 0.5f; // 초. 넓이 계산이 무거워서 가끔만 한다
    private const float DarkIntensity = 0.12f;

    private static readonly Rect Area = new(10f, 90f, 270f, 420f); // 픽셀

    [Tooltip("페인트를 관리하는 오브젝트")]
    [SerializeField] private PaintManager _manager;

    [Tooltip("밝은 환경과 어두운 환경을 바꿀 때 쓰는 조명")]
    [SerializeField] private Light _sun;

    private readonly float[] _areas = new float[5]; // 플레이어 번호(0~4)
    private string _stats = "";
    private float _nextRefreshTime; // 초
    private int _frameCount;
    private float _sunIntensity;
    private float _ambientIntensity;
    private Color _ambientSky;
    private Color _ambientEquator;
    private Color _ambientGround;
    private float _timeScale = 1f;
    private bool _isDark;
    private bool _isHidden;

    /// <summary>덩어리 크기 배율</summary>
    public float SizeScale { get; private set; } = 1f;

    /// <summary>발사 속도 배율</summary>
    public float SpeedScale { get; private set; } = 1f;

    /// <summary>화면 위치(픽셀)가 창 안에 있는지</summary>
    public bool Contains(Vector2 screenPosition) =>
        !_isHidden && Area.Contains(new Vector2(screenPosition.x, Screen.height - screenPosition.y));

    private void Awake()
    {
        _sunIntensity = _sun.intensity;
        _ambientIntensity = RenderSettings.ambientIntensity;
        _ambientSky = RenderSettings.ambientSkyColor;
        _ambientEquator = RenderSettings.ambientEquatorColor;
        _ambientGround = RenderSettings.ambientGroundColor;
    }

    private void OnDisable() => Time.timeScale = 1f;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.f1Key.wasPressedThisFrame) _isHidden = !_isHidden;
            if (keyboard.rKey.wasPressedThisFrame) _manager.Clear();
            if (keyboard.tKey.wasPressedThisFrame) SetTimeScale(_timeScale < 1f ? 1f : 0.15f);
            if (keyboard.lKey.wasPressedThisFrame) SetDark(!_isDark);
        }

        _frameCount++;
        if (Time.unscaledTime < _nextRefreshTime) return;
        float elapsed = Time.unscaledTime - _nextRefreshTime + RefreshInterval;
        RefreshStats(_frameCount / elapsed);
        _frameCount = 0;
        _nextRefreshTime = Time.unscaledTime + RefreshInterval;
    }

    private void OnGUI()
    {
        if (_isHidden) return;
        GUILayout.BeginArea(Area, GUI.skin.box);
        GUILayout.Label($"크기 {SizeScale:0.0}배");
        SizeScale = GUILayout.HorizontalSlider(SizeScale, 0.4f, 2.5f);
        GUILayout.Label($"발사 속도 {SpeedScale:0.0}배");
        SpeedScale = GUILayout.HorizontalSlider(SpeedScale, 0.3f, 2.5f);
        GUILayout.Label($"시간 {_timeScale:0.00}배 (T: 슬로우 모션)");
        float timeScale = GUILayout.HorizontalSlider(_timeScale, 0.02f, 1f);
        if (!Mathf.Approximately(timeScale, _timeScale)) SetTimeScale(timeScale);
        if (GUILayout.Button("칠 모두 지우기 (R)")) _manager.Clear();
        if (GUILayout.Button(_isDark ? "밝게 (L)" : "어둡게 (L)")) SetDark(!_isDark);
        GUILayout.Label(_stats);
        GUILayout.EndArea();
    }

    private void SetTimeScale(float timeScale)
    {
        _timeScale = timeScale;
        Time.timeScale = timeScale;
    }

    private void SetDark(bool isDark)
    {
        _isDark = isDark;
        float scale = isDark ? DarkIntensity : 1f;
        _sun.intensity = _sunIntensity * scale;
        RenderSettings.ambientIntensity = _ambientIntensity * scale;
        RenderSettings.ambientSkyColor = _ambientSky * scale;
        RenderSettings.ambientEquatorColor = _ambientEquator * scale;
        RenderSettings.ambientGroundColor = _ambientGround * scale;
    }

    private void RefreshStats(float framesPerSecond)
    {
        float total = _manager.GetAreas(_areas);
        int textureCount = 0;
        long memory = 0; // 바이트
        foreach (PaintSurface surface in _manager.Surfaces)
        {
            if (surface.TextureSize == 0) continue;
            textureCount++;
            memory += surface.TextureSize * (long)surface.TextureSize * 4;
        }
        _stats = $"FPS {framesPerSecond:0}\n"
            + $"덩어리 {_manager.Projectiles.Count} / {_manager.Projectiles.Capacity}\n"
            + $"물튀김 {_manager.SplashCount} / {_manager.Settings.Optimization.MaxSplashes}\n"
            + $"방울 {_manager.Droplets.Count} / {_manager.Droplets.Capacity}\n"
            + $"흐르는 줄기 {_manager.DripCount} / {_manager.Settings.Optimization.MaxDrips}\n"
            + $"칠 텍스처 {textureCount}장, {memory / 1048576f:0} MB\n"
            + $"칠한 넓이 {_areas[1]:0.0} m² ({_areas[1] / total * 100f:0.0}%)\n"
            + "F1: 이 창 숨기기";
    }
}
