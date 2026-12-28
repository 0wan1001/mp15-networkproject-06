using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 씬 이름과 씬 이동을 모아 둔 곳. 씬을 옮길 때는 여기 있는 함수만 쓴다.
/// </summary>
public static class SceneFlow
{
    public const string Title = "Title";
    public const string Lobby = "Lobby";
    public const string Room = "Room";
    public const string Game = "Game";

    /// <summary>내 PC만 옮긴다. 방에 접속하지 않았을 때 쓴다 (타이틀, 로비).</summary>
    public static void LoadLocal(string sceneName) => SceneManager.LoadScene(sceneName);

    /// <summary>방에 있는 모두를 함께 옮긴다. 호스트만 부른다 (대기실, 게임).</summary>
    public static void LoadForEveryone(string sceneName)
    {
        SceneEventProgressStatus status =
            NetworkManager.Singleton.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        if (status != SceneEventProgressStatus.Started)
        {
            Debug.LogError($"씬 이동 실패: {sceneName} ({status})");
        }
    }
}
