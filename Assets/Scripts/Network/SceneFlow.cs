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

    /// <summary>방에 있는 모두를 함께 옮긴다. 호스트만 부른다 (대기실, 게임). 화면을 가린 뒤에 옮긴다.</summary>
    public static void LoadForEveryone(string sceneName)
    {
        // 방을 만들고 로비에서 대기실로 갈 때는 가리지 않는다.
        if (LoadingScreen.Instance == null || SceneManager.GetActiveScene().name == Lobby) TryLoadNow(sceneName);
        else LoadingScreen.Instance.CoverAndLoad(sceneName);
    }

    /// <summary>화면을 가리지 않고 바로 모두 옮긴다. LoadingScreen이 부른다. 시작하지 못하면 false다.</summary>
    public static bool TryLoadNow(string sceneName)
    {
        SceneEventProgressStatus status =
            NetworkManager.Singleton.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        if (status == SceneEventProgressStatus.Started) return true;

        Debug.LogError($"씬 이동 실패: {sceneName} ({status})");
        return false;
    }
}
