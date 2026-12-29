using UnityEngine;

/// <summary>
/// 점수, 제한 시간, 팀이 완성되기 전에 임시 숫자로 결과창을 시험하는 버튼. 방장에게만 보인다.
/// 진짜 점수가 연결되면 이 파일과 게임 씬의 ResultTestPanel 오브젝트를 지운다.
/// </summary>
public class ResultTestPanel : MonoBehaviour
{
    private const int PaintableCellCount = 30720; // 칸. 놀이공원 어림값

    private static readonly Rect PanelArea = new(240f, 10f, 220f, 150f); // 픽셀
    private static readonly Color32[] SoloColors =
    {
        new(0xFF, 0x8A, 0x1F, 0xFF), new(0x12, 0x90, 0x4A, 0xFF), new(0x35, 0xC4, 0xF0, 0xFF), new(0x8A, 0x3F, 0xE0, 0xFF),
    };
    private static readonly Color32[] TeamColors = { new(0xFF, 0x8A, 0x1F, 0xFF), new(0x24, 0x56, 0xE6, 0xFF) };

    [Tooltip("결과를 보내는 오브젝트")]
    [SerializeField] private MatchResult _matchResult;

    private string _message = "시간이 끝났다고 치기";

    private void OnGUI()
    {
        if (!_matchResult.IsServer) return;

        GUILayout.BeginArea(PanelArea, GUI.skin.box);
        GUILayout.Label($"[테스트용] {_message}");
        if (GUILayout.Button("순위가 갈림")) Finish(11000, 8300, 5800, 3400);
        if (GUILayout.Button("1등 동점")) Finish(9000, 9000, 5000, 5000);
        if (GUILayout.Button("2등 동점")) Finish(11000, 6000, 6000, 3400);
        GUILayout.EndArea();
    }

    // 칸 수를 플레이어 번호 1~4 순서로 받는다.
    private void Finish(params int[] cellCounts)
    {
        bool isTeam = RoomService.Settings.Mode == RoomMode.Team;
        var players = new MatchPlayer[cellCounts.Length];
        for (int i = 0; i < players.Length; i++)
        {
            int team = i % 2;
            players[i] = new MatchPlayer
            {
                Number = i + 1,
                Team = team + 1,
                Nickname = $"플레이어{i + 1}",
                Color = isTeam ? TeamColors[team] : SoloColors[i],
                CellCount = cellCounts[i],
                Score = cellCounts[i] * 2,
            };
        }
        _message = _matchResult.TryFinish(players, PaintableCellCount) ? "결과를 보냄" : "연장 필요. 한 번 더 누르기";
    }
}
