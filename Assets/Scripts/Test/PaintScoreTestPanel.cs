using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 점수를 보여 주고, 혼자서도 덧칠을 시험하게 한다. 오른쪽 클릭한 바닥에 고른 번호로 페인트를 터뜨린다. 방장에게만 보인다.
/// 게임 화면에 진짜 점수가 나오면 이 파일과 게임 씬의 PaintScoreTestPanel을 지운다.
/// </summary>
public class PaintScoreTestPanel : MonoBehaviour
{
    private const float PaintRadius = 0.9f; // m. 캐릭터 기본 범위

    [Tooltip("점수를 세는 오브젝트")]
    [SerializeField] private PaintScore _score;

    [Tooltip("페인트를 관리하는 오브젝트")]
    [SerializeField] private PaintManager _manager;

    [Tooltip("마우스 위치를 찾는 카메라")]
    [SerializeField] private Camera _camera;

    [Tooltip("결과를 보내는 오브젝트. 게임 씬에만 있다")]
    [SerializeField] private MatchResult _matchResult;

    [Tooltip("창 위치와 크기 (픽셀)")]
    [SerializeField] private Rect _area = new(10f, 10f, 330f, 215f);

    private int _number = 2;
    private string _message = "시간이 끝났다고 치기 (진짜 점수)";

    // 점수는 호스트만 센다. 게임 씬만 따로 열었을 때는 NetworkManager가 없다.
    private static bool IsHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

    private void Update()
    {
        if (!IsHost) return;

        Keyboard keyboard = Keyboard.current;
        for (int number = 1; number <= PlayerNumbers.MaxPlayers; number++)
        {
            if (keyboard[Key.Digit1 + (number - 1)].wasPressedThisFrame) _number = number;
        }
        if (keyboard.cKey.wasPressedThisFrame)
        {
            _manager.Clear();
            _score.Clear();
        }

        Mouse mouse = Mouse.current;
        if (!mouse.rightButton.wasPressedThisFrame) return;
        Ray ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit)) return;

        PaintSettings settings = _manager.Settings;
        _manager.Splat(new PaintHit(hit.point, hit.normal, -hit.normal * settings.Splash.ReferenceSpeed,
            PaintRadius / settings.Splash.Radius, _manager.GetPlayerColor(_number), (byte)_number,
            Random.Range(1, int.MaxValue), PaintManager.IsPaintable(hit.collider)));
    }

    private void OnGUI()
    {
        if (!IsHost) return;

        GUILayout.BeginArea(_area, GUI.skin.box);
        GUILayout.Label($"[테스트용] 칠할 수 있는 칸 {_score.PaintableCellCount:N0}");
        float unpainted = 1f;
        for (int number = 1; number <= PlayerNumbers.MaxPlayers; number++)
        {
            float ratio = _score.GetRatio(number);
            unpainted -= ratio;
            GUI.contentColor = _manager.GetPlayerColor(number);
            GUILayout.Label($"{(number == _number ? "▶ " : "")}{number}번  {ratio * 100f:0.00}%  스코어 {_score.GetScore(number):N0}");
        }
        GUI.contentColor = Color.white;
        GUILayout.Label($"안 칠함  {unpainted * 100f:0.00}%");
        GUILayout.Label("왼쪽 클릭: 총알(1번)   C: 모두 지우기");
        GUILayout.Label($"1~4: 번호 고르기   오른쪽 클릭: {_number}번으로 칠하기");
        if (_matchResult != null && GUILayout.Button(_message))
        {
            _message = _matchResult.TryFinish(_score.GetMatchPlayers(), _score.PaintableCellCount)
                ? "결과를 보냄"
                : "1등 동점이라 연장. 끝나면 다시 누르기";
        }
        GUILayout.EndArea();
    }
}
