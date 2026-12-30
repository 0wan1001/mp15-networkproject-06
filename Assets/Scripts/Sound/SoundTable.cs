using UnityEngine;

/// <summary>배경음과 공통 효과음 목록. SoundPlayer가 읽는다. 비워 둔 칸은 소리가 나지 않는다.</summary>
[CreateAssetMenu(fileName = "SoundTable", menuName = "Game/Sound Table")]
public class SoundTable : ScriptableObject
{
    [Header("배경음")]
    [Tooltip("타이틀 화면 배경음")]
    [SerializeField] private AudioClip _titleBgm;

    [Tooltip("로비 배경음")]
    [SerializeField] private AudioClip _lobbyBgm;

    [Tooltip("대기실 배경음")]
    [SerializeField] private AudioClip _roomBgm;

    [Tooltip("게임 배경음")]
    [SerializeField] private AudioClip _gameBgm;

    [Header("효과음")]
    [Tooltip("버튼을 누를 때 나는 소리")]
    [SerializeField] private AudioClip _buttonClick;

    /// <summary>버튼을 누를 때 나는 소리. 비어 있으면 null이다.</summary>
    public AudioClip ButtonClick => _buttonClick;

    /// <summary>씬에 맞는 배경음. 비어 있거나 모르는 씬이면 null이다.</summary>
    public AudioClip GetBgm(string sceneName) => sceneName switch
    {
        SceneFlow.Title => _titleBgm,
        SceneFlow.Lobby => _lobbyBgm,
        SceneFlow.Room => _roomBgm,
        SceneFlow.Game => _gameBgm,
        _ => null,
    };
}
