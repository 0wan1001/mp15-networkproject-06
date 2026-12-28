using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 로그인과 방 만들기 없이 씬 이동과 접속을 시험하는 임시 버튼. 한 PC 안에서만 접속된다.
/// 방 만들기 기능이 완성되면 이 파일과 NetworkManager 프리팹의 컴포넌트를 지운다.
/// </summary>
[RequireComponent(typeof(NetworkManager))]
public class DevFlowPanel : MonoBehaviour
{
    private const float PanelWidth = 220f; // 픽셀
    private const float PanelHeight = 200f; // 픽셀

    private NetworkManager _networkManager;

    // Play가 끝날 때 NetworkManager.Singleton이 먼저 비워지므로 직접 들고 있는다.
    private void Awake() => _networkManager = GetComponent<NetworkManager>();

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10f, 10f, PanelWidth, PanelHeight), GUI.skin.box);
        DrawButtons(SceneManager.GetActiveScene().name);
        GUILayout.EndArea();
    }

    private void DrawButtons(string sceneName)
    {
        GUILayout.Label($"[테스트용] {sceneName}");

        if (!_networkManager.IsListening)
        {
            if (sceneName == SceneFlow.Title)
            {
                if (GUILayout.Button("로비로")) SceneFlow.LoadLocal(SceneFlow.Lobby);
                return;
            }

            if (GUILayout.Button("방장으로 시작") && _networkManager.StartHost()) SceneFlow.LoadForEveryone(SceneFlow.Room);
            if (GUILayout.Button("참가")) _networkManager.StartClient();
            if (GUILayout.Button("타이틀로")) SceneFlow.LoadLocal(SceneFlow.Title);
            return;
        }

        PlayerNumbers numbers = PlayerNumbers.Instance;
        GUILayout.Label(numbers != null ? $"내 번호: {numbers.LocalNumber}" : "접속 중...");

        if (_networkManager.IsServer && sceneName == SceneFlow.Room && GUILayout.Button("게임 시작"))
        {
            SceneFlow.LoadForEveryone(SceneFlow.Game);
        }
        if (_networkManager.IsServer && sceneName == SceneFlow.Game && GUILayout.Button("대기실로"))
        {
            SceneFlow.LoadForEveryone(SceneFlow.Room);
        }
        if (GUILayout.Button("나가기"))
        {
            _networkManager.Shutdown();
            SceneFlow.LoadLocal(SceneFlow.Lobby);
        }
    }
}
