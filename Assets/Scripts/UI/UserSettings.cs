using System;
using UnityEngine;

/// <summary>환경 설정 값 한 벌. 설정창이 화면에 보이는 값과 저장된 값을 비교할 때도 쓴다.</summary>
public struct UserSettingsData
{
    /// <summary>마스터 볼륨 (0~100). 실제 크기는 마스터 × 각 볼륨이다.</summary>
    public int MasterVolume;

    /// <summary>배경음 볼륨 (0~100)</summary>
    public int BgmVolume;

    /// <summary>효과음 볼륨 (0~100)</summary>
    public int SfxVolume;

    /// <summary>해상도 (픽셀)</summary>
    public Vector2Int Resolution;

    /// <summary>전체 화면이면 true, 창 모드면 false</summary>
    public bool IsFullScreen;

    /// <summary>마우스 감도 (0~100)</summary>
    public int Sensitivity;
}

/// <summary>
/// 환경 설정을 이 PC에 저장하고 읽는다. 다른 사람과 맞추지 않는다. SettingsPopup이 부른다.
/// 볼륨은 SoundPlayer가 쓴다. 마우스 감도는 아직 저장만 한다. 조준을 만드는 쪽이 Load로 읽어서 쓴다.
/// </summary>
public static class UserSettings
{
    private const string MasterVolumeKey = "Settings.MasterVolume";
    private const string BgmVolumeKey = "Settings.BgmVolume";
    private const string SfxVolumeKey = "Settings.SfxVolume";
    private const string WidthKey = "Settings.Width";
    private const string HeightKey = "Settings.Height";
    private const string FullScreenKey = "Settings.FullScreen";
    private const string SensitivityKey = "Settings.Sensitivity";

    /// <summary>설정을 저장했을 때. 저장한 값을 준다.</summary>
    public static event Action<UserSettingsData> OnSaved;

    /// <summary>처음 값. 해상도는 모니터 크기다.</summary>
    public static UserSettingsData Default => new()
    {
        MasterVolume = 80,
        BgmVolume = 70,
        SfxVolume = 85,
        Resolution = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight),
        IsFullScreen = true,
        Sensitivity = 50,
    };

    /// <summary>저장된 설정을 읽는다. 저장한 적이 없는 항목은 처음 값이다.</summary>
    public static UserSettingsData Load()
    {
        UserSettingsData settings = Default;
        settings.MasterVolume = PlayerPrefs.GetInt(MasterVolumeKey, settings.MasterVolume);
        settings.BgmVolume = PlayerPrefs.GetInt(BgmVolumeKey, settings.BgmVolume);
        settings.SfxVolume = PlayerPrefs.GetInt(SfxVolumeKey, settings.SfxVolume);
        settings.Resolution.x = PlayerPrefs.GetInt(WidthKey, settings.Resolution.x);
        settings.Resolution.y = PlayerPrefs.GetInt(HeightKey, settings.Resolution.y);
        settings.IsFullScreen = PlayerPrefs.GetInt(FullScreenKey, settings.IsFullScreen ? 1 : 0) == 1;
        settings.Sensitivity = PlayerPrefs.GetInt(SensitivityKey, settings.Sensitivity);
        return settings;
    }

    /// <summary>설정을 저장하고 화면에 바로 적용한다. 다음에 켤 때의 화면 크기는 Unity가 기억한다.</summary>
    public static void Save(UserSettingsData settings)
    {
        UserSettingsData old = Load();
        PlayerPrefs.SetInt(MasterVolumeKey, settings.MasterVolume);
        PlayerPrefs.SetInt(BgmVolumeKey, settings.BgmVolume);
        PlayerPrefs.SetInt(SfxVolumeKey, settings.SfxVolume);
        PlayerPrefs.SetInt(WidthKey, settings.Resolution.x);
        PlayerPrefs.SetInt(HeightKey, settings.Resolution.y);
        PlayerPrefs.SetInt(FullScreenKey, settings.IsFullScreen ? 1 : 0);
        PlayerPrefs.SetInt(SensitivityKey, settings.Sensitivity);
        PlayerPrefs.Save();
        OnSaved?.Invoke(settings);

        // 화면 항목을 안 바꿨으면 건드리지 않는다. Alt+Enter로 바꾼 화면 모드가 볼륨만 적용해도 되돌아가기 때문이다.
        if (settings.Resolution == old.Resolution && settings.IsFullScreen == old.IsFullScreen) return;

        // 에디터의 Play에서는 화면이 바뀌지 않는다. 빌드한 게임에서만 바뀐다.
        FullScreenMode mode = settings.IsFullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Screen.SetResolution(settings.Resolution.x, settings.Resolution.y, mode);
    }
}
