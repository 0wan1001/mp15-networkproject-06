using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 배경음과 효과음을 튼다. 게임을 켜면 저절로 하나 생기고, 씬이 바뀌어도 남는다. 씬에 넣지 않는다.
/// 씬이 바뀌면 배경음을 바꾸고, 버튼을 누르면 버튼 소리를 낸다. 볼륨은 환경 설정을 따른다.
/// </summary>
public class SoundPlayer : MonoBehaviour
{
    private const string TableName = "SoundTable";
    private const float MaxVolume = 100f; // %. 환경 설정의 볼륨은 0~100이다

    private static SoundPlayer _instance;

    private readonly List<RaycastResult> _hits = new();

    private SoundTable _table;
    private AudioSource _bgmSource;
    private AudioSource _effectSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        GameObject player = new(nameof(SoundPlayer));
        DontDestroyOnLoad(player);
        _instance = player.AddComponent<SoundPlayer>();
    }

    /// <summary>효과음을 한 번 튼다. 여러 개를 겹쳐 틀 수 있다. 비어 있으면 아무 일도 하지 않는다.</summary>
    public static void PlayEffect(AudioClip clip)
    {
        // 게임을 끄는 중에는 먼저 사라졌을 수 있다.
        if (clip != null && _instance != null) _instance._effectSource.PlayOneShot(clip);
    }

    private void Awake()
    {
        _table = Resources.Load<SoundTable>(TableName);
        _bgmSource = AddSource();
        _bgmSource.loop = true;
        _effectSource = AddSource();
        ApplyVolume(UserSettings.Load());

        UserSettings.OnSaved += ApplyVolume;
        SceneManager.sceneLoaded += PlayBgm;
        AudioSettings.OnAudioConfigurationChanged += ResumeBgm;
    }

    private void OnDestroy()
    {
        UserSettings.OnSaved -= ApplyVolume;
        SceneManager.sceneLoaded -= PlayBgm;
        AudioSettings.OnAudioConfigurationChanged -= ResumeBgm;
        AudioListener.volume = 1f;
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame || EventSystem.current == null) return;

        // 버튼마다 붙이지 않고 여기서 한꺼번에 처리한다. 나중에 생기는 방 목록 버튼도 소리가 난다.
        PointerEventData pointer = new(EventSystem.current) { position = mouse.position.ReadValue() };
        EventSystem.current.RaycastAll(pointer, _hits);
        if (_hits.Count == 0) return;

        Button button = _hits[0].gameObject.GetComponentInParent<Button>();
        if (button != null && button.IsInteractable()) PlayEffect(_table.ButtonClick);
    }

    // 두 씬의 배경음이 같으면 끊지 않고 이어서 튼다.
    private void PlayBgm(Scene scene, LoadSceneMode mode)
    {
        AudioClip clip = _table.GetBgm(scene.name);
        if (_bgmSource.clip == clip) return;

        _bgmSource.clip = clip;
        if (clip != null) _bgmSource.Play();
    }

    // 헤드폰을 꽂거나 빼면 Unity가 모든 소리를 멈춘다.
    private void ResumeBgm(bool isDeviceChanged)
    {
        if (_bgmSource.clip != null) _bgmSource.Play();
    }

    // 마스터는 게임의 모든 소리에 곱해진다. 그래서 다른 AudioSource로 튼 소리도 따라온다.
    private void ApplyVolume(UserSettingsData settings)
    {
        AudioListener.volume = settings.MasterVolume / MaxVolume;
        _bgmSource.volume = settings.BgmVolume / MaxVolume;
        _effectSource.volume = settings.SfxVolume / MaxVolume;
    }

    private AudioSource AddSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        return source;
    }
}
