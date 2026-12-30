using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 타이틀, 대기실, 게임 화면이 완성되기 전에 씬 이동을 시험하는 임시 버튼.
/// 각 화면에 진짜 버튼이 생기면 이 파일과 NetworkManager 프리팹의 컴포넌트를 지운다.
/// </summary>
[RequireComponent(typeof(NetworkManager))]
public class DevFlowPanel : MonoBehaviour
{
    private const float PanelWidth = 220f; // 픽셀
    private const float PanelHeight = 200f; // 픽셀
    private const float LobbyTop = 0.18f; // 화면 높이에 대한 비율. 로비에서는 왼쪽 위 프로필 칸을 가리지 않게 내린다

    private NetworkManager _networkManager;

    // Play가 끝날 때 NetworkManager.Singleton이 먼저 비워지므로 직접 들고 있는다.
    private void Awake() => _networkManager = GetComponent<NetworkManager>();

    private void OnGUI()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        float top = sceneName == SceneFlow.Lobby ? Screen.height * LobbyTop : 10f;
        GUILayout.BeginArea(new Rect(10f, top, PanelWidth, PanelHeight), GUI.skin.box);
        DrawButtons(sceneName);
        GUILayout.EndArea();
    }

    private void DrawButtons(string sceneName)
    {
        GUILayout.Label($"[테스트용] {sceneName}");

        if (!RoomService.IsInRoom)
        {
            GUI.enabled = !RoomService.IsBusy;
            if (sceneName == SceneFlow.Title && GUILayout.Button("로비로")) SceneFlow.LoadLocal(SceneFlow.Lobby);
            if (sceneName == SceneFlow.Lobby && GUILayout.Button("타이틀로")) SceneFlow.LoadLocal(SceneFlow.Title);
            GUI.enabled = true;
            return;
        }

        PlayerNumbers numbers = PlayerNumbers.Instance;
        GUILayout.Label(numbers != null ? $"내 번호: {numbers.LocalNumber}" : "접속 끊김");

        GUI.enabled = !RoomService.IsBusy;
        if (_networkManager.IsServer && sceneName == SceneFlow.Room && GUILayout.Button("게임 시작")) StartGame();
        if (_networkManager.IsServer && sceneName == SceneFlow.Game && GUILayout.Button("대기실로")) ReturnToRoom();
        if (GUILayout.Button("나가기")) _ = RoomService.LeaveMatchAsync();
        GUI.enabled = true;
    }

    private async void StartGame()
    {
        if (await RoomService.CloseEntryAsync()) SceneFlow.LoadForEveryone(SceneFlow.Game);
    }

    private void ReturnToRoom()
    {
        SceneFlow.LoadForEveryone(SceneFlow.Room);
        _ = RoomService.OpenEntryAsync();
    }
}
