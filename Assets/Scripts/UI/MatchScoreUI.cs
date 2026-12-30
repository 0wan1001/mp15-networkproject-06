using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>게임 화면 위쪽의 점수. 플레이어 칸과 색 막대를 채운다.</summary>
public class MatchScoreUI : MonoBehaviour
{
    private const int MinTextPercent = 5; // %. 막대가 이보다 좁으면 글자를 숨긴다
    private const float OrderDelay = 1f; // 초. 순위가 바뀌고 이만큼 지나야 칸을 옮긴다. 비슷한 점수에서 왔다 갔다 하지 않게 한다
    private const float CardSpeed = 1200f; // UI 픽셀/초. 칸이 옆으로 움직이는 속도

    [Tooltip("모두에게 보내진 칸 수")]
    [SerializeField] private PaintScoreSync _score;

    [Tooltip("시간 왼쪽 칸. 시간에서 먼 쪽부터")]
    [SerializeField] private PlayerScoreUI[] _leftCards;

    [Tooltip("시간 오른쪽 칸. 시간에서 가까운 쪽부터")]
    [SerializeField] private PlayerScoreUI[] _rightCards;

    [Tooltip("막대 조각 4개. 왼쪽부터")]
    [SerializeField] private Image[] _segments;

    [Tooltip("막대 조각 위의 퍼센트 글자. 팀전에만 보인다")]
    [SerializeField] private Text[] _segmentTexts;

    [Tooltip("막대 위의 1등 왕관 4개. 조각과 순서가 같다. 개인전에만 보인다")]
    [SerializeField] private RectTransform[] _segmentCrowns;

    // 나간 사람의 칸도 점수가 남아서, 시작할 때 읽은 정보를 끝까지 쓴다.
    private readonly List<RoomSlot> _players = new();
    private readonly List<Color> _colors = new();
    private readonly List<PlayerScoreUI> _cards = new();

    // 화면에 왼쪽부터 보이는 순서. 값은 위 목록의 자리다. 개인전에서는 순위대로 바뀐다.
    private readonly List<int> _order = new();
    private readonly List<Vector2> _cardPositions = new();
    private float _reorderTime;
    private int _bestCells; // 1등의 칸 수
    private bool _isTeam;
    private int _leftCount;

    /// <summary>방에 있는 사람들을 칸에 넣는다. 내 캐릭터가 생기면 GameHudUI가 한 번 부른다.</summary>
    public void ShowPlayers()
    {
        RoomSlots slots = RoomSlots.Instance;
        _isTeam = RoomService.Settings.Mode == RoomMode.Team;
        slots.TryGetSlot(PlayerNumbers.Instance.LocalNumber, out RoomSlot mine);
        for (int number = 1; number <= PlayerNumbers.MaxPlayers; number++)
        {
            if (slots.TryGetSlot(number, out RoomSlot slot)) _players.Add(slot);
        }
        // 팀전은 나, 우리 팀, 상대 팀 순서로 세운다. 개인전은 번호 순서로 시작해서 순위대로 바뀐다.
        _players.Sort((a, b) => GetOrder(a, mine).CompareTo(GetOrder(b, mine)));
        _leftCount = _isTeam ? _players.FindAll(p => p.Team == mine.Team).Count : (_players.Count + 1) / 2;

        for (int i = 0; i < _players.Count; i++)
        {
            // 접속이 끊기면 RoomSlots가 먼저 사라져서, 색도 여기서 읽어 둔다.
            _colors.Add(slots.GetColor(_players[i]));
            // 한쪽에 한 명이면 시간에 가까운 칸을 쓴다.
            PlayerScoreUI card = i < _leftCount ? _leftCards[_leftCards.Length - _leftCount + i] : _rightCards[i - _leftCount];
            card.Show(_players[i], _colors[i], _players[i].Number == mine.Number);
            _cards.Add(card);
            _order.Add(i);
            _cardPositions.Add(((RectTransform)card.transform).anchoredPosition);
        }
    }

    private int GetOrder(RoomSlot slot, RoomSlot mine)
    {
        if (!_isTeam) return slot.Number;
        if (slot.Number == mine.Number) return 0;
        return slot.Number + (slot.Team == mine.Team ? 0 : PlayerNumbers.MaxPlayers);
    }

    private void Update()
    {
        if (!_isTeam) UpdateRanking();

        int total = Mathf.Max(_score.PaintableCellCount, 1);
        int segment = 0;
        int start = 0; // 이번 조각이 시작하는 칸 수
        int count = 0; // 이번 조각의 칸 수
        for (int i = 0; i < _players.Count; i++)
        {
            // 상대 팀은 막대의 오른쪽 끝에 붙인다. 안 칠한 땅은 가운데에 남는다.
            if (_isTeam && i == _leftCount) start = total - GetRightCount();

            int index = _order[i];
            int cells = GetCells(index);
            _cards[index].SetPercent(ToPercent(cells));
            count += cells;
            // 팀전은 팀의 마지막 사람까지 더한 뒤에 한 조각으로 그린다.
            bool isLast = i == _leftCount - 1 || i == _players.Count - 1;
            if (_isTeam && !isLast) continue;

            ShowCrown(segment, start, count, total, !_isTeam && IsLeader(index));
            ShowSegment(segment++, start, count, total, _colors[index]);
            start += count;
            count = 0;
        }
    }

    // 개인전: 1등에게 왕관을 주고, 칸을 1등부터 왼쪽에서 세운다.
    private void UpdateRanking()
    {
        _bestCells = 0;
        bool isSorted = true;
        for (int i = 0; i < _order.Count; i++)
        {
            int cells = GetCells(_order[i]);
            _bestCells = Mathf.Max(_bestCells, cells);
            if (i > 0 && cells > GetCells(_order[i - 1])) isSorted = false;
        }

        if (isSorted) _reorderTime = Time.time + OrderDelay;
        else if (Time.time >= _reorderTime) SortByCells();

        for (int i = 0; i < _order.Count; i++)
        {
            PlayerScoreUI card = _cards[_order[i]];
            card.SetLeader(IsLeader(_order[i]));
            RectTransform rect = (RectTransform)card.transform;
            rect.anchoredPosition = Vector2.MoveTowards(rect.anchoredPosition, _cardPositions[i], CardSpeed * Time.deltaTime);
        }
    }

    // 동점이면 함께 1등이다. 아무도 안 칠했으면 1등이 없다.
    private bool IsLeader(int index) => _bestCells > 0 && GetCells(index) == _bestCells;

    // 동점인 사람끼리는 자리를 바꾸지 않는다.
    private void SortByCells()
    {
        for (int i = 1; i < _order.Count; i++)
        for (int j = i; j > 0 && GetCells(_order[j]) > GetCells(_order[j - 1]); j--)
        {
            (_order[j], _order[j - 1]) = (_order[j - 1], _order[j]);
        }
    }

    // 상대 팀이 칠한 칸 수의 합
    private int GetRightCount()
    {
        int count = 0;
        for (int i = _leftCount; i < _players.Count; i++) count += GetCells(i);
        return count;
    }

    private int GetCells(int index) => _score.GetCellCount(_players[index].Number);

    private void ShowSegment(int index, int start, int count, int total, Color color)
    {
        RectTransform rect = _segments[index].rectTransform;
        rect.anchorMin = new Vector2((float)start / total, 0f);
        rect.anchorMax = new Vector2((float)(start + count) / total, 1f);
        _segments[index].color = color;
        _segments[index].gameObject.SetActive(count > 0);
        int percent = ToPercent(count);
        _segmentTexts[index].text = _isTeam && percent >= MinTextPercent ? $"{percent}%" : "";
    }

    // 1등 조각의 가운데 위에 왕관을 놓는다.
    private void ShowCrown(int index, int start, int count, int total, bool isLeader)
    {
        RectTransform crown = _segmentCrowns[index];
        crown.gameObject.SetActive(isLeader);
        Vector2 anchor = new((start + count * 0.5f) / total, 1f);
        crown.anchorMin = anchor;
        crown.anchorMax = anchor;
    }

    // 결과창과 같은 방식으로 반올림한다.
    private int ToPercent(int count) =>
        _score.PaintableCellCount == 0 ? 0 : Mathf.RoundToInt(100f * count / _score.PaintableCellCount);
}
