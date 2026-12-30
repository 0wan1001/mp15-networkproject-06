using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>결과창. MatchResult가 보낸 값을 그대로 보여 준다. 개인전은 등수 목록, 팀전은 팀 카드 2장이다.</summary>
public class ResultUI : MonoBehaviour
{
    private static readonly Color DarkTextColor = new Color32(0x15, 0x16, 0x2A, 0xFF);

    // 이보다 밝은 색 위에는 어두운 글자를 쓴다 (0~1).
    private const float BrightThreshold = 0.5f;

    [Tooltip("결과를 보내 주는 오브젝트")]
    [SerializeField] private MatchResult _matchResult;

    [Tooltip("결과창 전체. 결과가 오면 켠다")]
    [SerializeField] private GameObject _window;

    [Tooltip("배경 물감. 등수 순서대로 앞 두 사람의 색을 입힌다")]
    [SerializeField] private RawImage[] _splats;

    [Tooltip("승패 또는 등수 글자")]
    [SerializeField] private Text _titleText;

    [Tooltip("확인 버튼")]
    [SerializeField] private Button _confirmButton;

    [Tooltip("전적 저장 상태 글자")]
    [SerializeField] private Text _saveText;

    [Header("개인전")]
    [Tooltip("개인전 목록 전체")]
    [SerializeField] private GameObject _soloPanel;
    [Tooltip("위에서부터 줄 4개")]
    [SerializeField] private ResultRowUI[] _soloRows;
    [Tooltip("줄마다 있는 등수 판")]
    [SerializeField] private Image[] _rankPlates;
    [Tooltip("줄마다 있는 등수 글자")]
    [SerializeField] private Text[] _rankTexts;
    [Tooltip("1등부터 4등까지 등수 판 그림")]
    [SerializeField] private Sprite[] _rankPlateSprites;

    [Header("팀전")]
    [Tooltip("팀 카드 전체")]
    [SerializeField] private GameObject _teamPanel;
    [Tooltip("왼쪽 우리 팀, 오른쪽 상대 팀")]
    [SerializeField] private TeamCard[] _teamCards;

    /// <summary>확인을 눌렀을 때. 대기실로 돌아가는 쪽이 구독한다.</summary>
    public event Action OnConfirmClicked;

    private void Awake() => _confirmButton.onClick.AddListener(() => OnConfirmClicked?.Invoke());

    private void OnEnable() => _matchResult.OnResultReceived += Show;

    private void OnDisable() => _matchResult.OnResultReceived -= Show;

    private void Show(ResultRow[] rows, bool isTeam)
    {
        int myNumber = PlayerNumbers.Instance.LocalNumber;
        ResultRow mine = rows.First(row => row.Number == myNumber);

        _titleText.text = GetTitle(mine, isTeam);
        for (int i = 0; i < _splats.Length; i++) _splats[i].color = rows[Mathf.Min(i, rows.Length - 1)].Color;

        _soloPanel.SetActive(!isTeam);
        _teamPanel.SetActive(isTeam);
        if (isTeam) ShowTeams(rows, mine);
        else ShowSolo(rows, myNumber);

        _window.SetActive(true);
        SaveRecord(mine);
    }

    private async void SaveRecord(ResultRow mine)
    {
        if (PlayerAccount.UserId == null)
        {
            _saveText.text = "로그인하지 않아 전적을 저장하지 않아요";
            return;
        }

        _saveText.text = "저장 중";
        bool isSaved = await PlayerRecord.SaveMatchAsync(Guid.NewGuid().ToString(), mine.Outcome, mine.Score);
        // 저장하는 동안 대기실로 돌아갔을 수 있다. 저장은 끝까지 된다.
        if (this == null) return;
        _saveText.text = isSaved ? "저장 완료" : "전적을 저장하지 못했어요";
    }

    private static string GetTitle(ResultRow mine, bool isTeam)
    {
        if (mine.Outcome == MatchOutcome.Draw) return "무승부";
        if (!isTeam) return $"{mine.Rank}등!";
        return mine.Outcome == MatchOutcome.Win ? "승리!" : "패배";
    }

    private void ShowSolo(ResultRow[] rows, int myNumber)
    {
        for (int i = 0; i < _soloRows.Length; i++)
        {
            if (i >= rows.Length)
            {
                _soloRows[i].gameObject.SetActive(false);
                continue;
            }

            // 동점이면 줄 순서와 등수가 다르다.
            _rankPlates[i].sprite = _rankPlateSprites[rows[i].Rank - 1];
            _rankTexts[i].text = rows[i].Rank.ToString();
            _rankTexts[i].color = rows[i].Rank < _rankPlateSprites.Length ? DarkTextColor : Color.white;
            _soloRows[i].Show(rows[i], rows[i].Number == myNumber, false);
        }
    }

    private void ShowTeams(ResultRow[] rows, ResultRow mine)
    {
        ShowTeam(_teamCards[0], "우리 팀", rows.Where(row => row.Team == mine.Team).ToArray(), mine.Number);
        ShowTeam(_teamCards[1], "상대 팀", rows.Where(row => row.Team != mine.Team).ToArray(), mine.Number);
    }

    private static void ShowTeam(TeamCard card, string teamName, ResultRow[] members, int myNumber)
    {
        // 상대 팀이 모두 나갔을 수 있다.
        card.Root.SetActive(members.Length > 0);
        if (members.Length == 0) return;

        Color teamColor = members[0].Color;
        Color textColor = teamColor.grayscale > BrightThreshold ? DarkTextColor : Color.white;
        card.Header.color = teamColor;
        card.NameText.text = teamName;
        card.NameText.color = textColor;
        card.ScoreText.text = $"스코어 {members[0].TeamScore:N0}";
        card.ScoreText.color = textColor;
        card.PercentText.text = $"{members[0].TeamPercent}%";
        card.PercentText.color = textColor;

        for (int i = 0; i < card.Rows.Length; i++)
        {
            if (i < members.Length) card.Rows[i].Show(members[i], members[i].Number == myNumber, true);
            else card.Rows[i].gameObject.SetActive(false);
        }
    }

    /// <summary>팀 카드 한 장에 들어가는 것들</summary>
    [Serializable]
    private class TeamCard
    {
        [Tooltip("카드 전체")]
        public GameObject Root;
        [Tooltip("위쪽 띠. 팀 색을 입힌다")]
        public Image Header;
        [Tooltip("팀 이름 글자")]
        public Text NameText;
        [Tooltip("팀 스코어 글자")]
        public Text ScoreText;
        [Tooltip("팀 퍼센트 글자")]
        public Text PercentText;
        [Tooltip("팀원 줄 2개")]
        public ResultRowUI[] Rows;
    }
}
