using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 맵 바닥을 칸으로 나눠 누가 칠했는지 센다. 칸의 주인은 맨 위에 칠한 사람 한 명뿐이라, 덧칠당하면 점수가 줄어든다.
/// 호스트만 센다. 규칙은 Docs/Tech/paint-score.md
/// </summary>
public class PaintScore : MonoBehaviour
{
    private const float CellSize = 0.25f; // m. 08-페인트-명세.md
    private const float ProbeHeight = 100f; // m. 이 높이에서 내려다본다. 맵에서 가장 높은 것보다 높아야 한다
    private const byte Excluded = byte.MaxValue; // 벽, 장애물, 담이 있는 칸

    // 한 칸을 내려다볼 때 겹쳐 있을 수 있는 최대 개수
    private readonly RaycastHit[] _hits = new RaycastHit[16];

    // 플레이어 번호가 순서다. 0은 쓰지 않는다.
    private readonly int[] _scores = new int[PlayerNumbers.MaxPlayers + 1];
    private readonly int[] _teams = new int[PlayerNumbers.MaxPlayers + 1];

    [Tooltip("페인트를 관리하는 오브젝트")]
    [SerializeField] private PaintManager _manager;

    [Tooltip("점수를 세는 바닥. 게임 중에 생기는 맵이면 비워 두고 Build를 부른다")]
    [SerializeField] private Collider _floor;

    private byte[] _owners = Array.Empty<byte>(); // 0 = 안 칠함, 1~4 = 플레이어 번호
    private Vector3 _origin; // 첫 칸의 모서리
    private int _columns;
    private int _rows;

    /// <summary>칠할 수 있는 전체 칸 수 (= 100%)</summary>
    public int PaintableCellCount { get; private set; }

    private void OnEnable() => _manager.OnSplatSpread += Claim;

    private void OnDisable() => _manager.OnSplatSpread -= Claim;

    private void Start()
    {
        if (_floor != null) Build(_floor);
    }

    /// <summary>바닥을 칸으로 나누고 점수를 처음부터 센다. 맵이 생긴 뒤, 게임을 시작하기 전에 부른다.</summary>
    public void Build(Collider floor)
    {
        // 방금 만든 맵의 위치를 물리에 바로 알린다.
        Physics.SyncTransforms();
        Bounds bounds = floor.bounds;
        _origin = new Vector3(bounds.min.x, bounds.max.y, bounds.min.z);
        _columns = Mathf.CeilToInt(bounds.size.x / CellSize);
        _rows = Mathf.CeilToInt(bounds.size.z / CellSize);
        _owners = new byte[_columns * _rows];
        Array.Clear(_scores, 0, _scores.Length);
        PaintableCellCount = 0;
        for (int i = 0; i < _owners.Length; i++)
        {
            if (IsOpenFloor(GetCenter(i % _columns, i / _columns), floor)) PaintableCellCount++;
            else _owners[i] = Excluded;
        }
    }

    /// <summary>플레이어 번호(1~4)의 스코어. 지금 그 사람 색으로 남아 있는 칸 수다.</summary>
    public int GetScore(int playerNumber) => _scores[playerNumber];

    /// <summary>플레이어 번호(1~4)가 칠한 비율 (0~1)</summary>
    public float GetRatio(int playerNumber) => PaintableCellCount > 0 ? (float)_scores[playerNumber] / PaintableCellCount : 0f;

    /// <summary>
    /// 방에 남은 사람들의 기록. 게임이 끝날 때 호스트가 PaintableCellCount와 함께 MatchResult.TryFinish에 넘긴다.
    /// 나간 사람은 팀원이 남아 있을 때만 넣는다. 칠한 칸이 팀 합계에 남아야 하기 때문이다.
    /// </summary>
    public List<MatchPlayer> GetMatchPlayers()
    {
        var players = new List<MatchPlayer>();
        for (int number = 1; number <= PlayerNumbers.MaxPlayers; number++)
        {
            if (!RoomSlots.Instance.TryGetSlot(number, out RoomSlot slot))
            {
                int team = _teams[number];
                if (team == 0 || RoomSlots.Instance.GetTeamCount(team) == 0) continue;
                players.Add(new MatchPlayer
                {
                    Number = number,
                    Team = team,
                    CellCount = _scores[number],
                    Score = _scores[number],
                    HasLeft = true,
                });
                continue;
            }
            players.Add(new MatchPlayer
            {
                Number = number,
                Team = slot.Team,
                Nickname = slot.Nickname.ToString(),
                Color = RoomSlots.Instance.GetColor(slot),
                CellCount = _scores[number],
                Score = _scores[number],
            });
        }
        return players;
    }

    /// <summary>칠한 칸을 모두 비운다. 100% 기준은 그대로다.</summary>
    public void Clear()
    {
        Array.Clear(_scores, 0, _scores.Length);
        for (int i = 0; i < _owners.Length; i++)
        {
            if (_owners[i] != Excluded) _owners[i] = 0;
        }
    }

    // 얼룩 안에 가운데가 들어온 칸의 주인을 바꾼다. 화면 그림과 같은 식을 쓴다.
    private void Claim(PaintStroke stroke)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        // 벽에 터진 페인트는 색만 남고 점수는 없다.
        if (stroke.Normal.y < 0.5f) return;

        byte number = stroke.PlayerNumber;
        _teams[number] = GetTeam(number);

        Bounds bounds = stroke.Bounds;
        int left = Mathf.Max(Mathf.FloorToInt((bounds.min.x - _origin.x) / CellSize), 0);
        int right = Mathf.Min(Mathf.FloorToInt((bounds.max.x - _origin.x) / CellSize), _columns - 1);
        int bottom = Mathf.Max(Mathf.FloorToInt((bounds.min.z - _origin.z) / CellSize), 0);
        int top = Mathf.Min(Mathf.FloorToInt((bounds.max.z - _origin.z) / CellSize), _rows - 1);
        for (int row = bottom; row <= top; row++)
        for (int column = left; column <= right; column++)
        {
            ref byte owner = ref _owners[row * _columns + column];
            if (owner == Excluded || owner == number || IsTeammate(owner, number)) continue;
            if (stroke.GetDistance(GetCenter(column, row), Vector3.up) <= 0f) continue;

            if (owner != PlayerNumbers.None) _scores[owner]--;
            _scores[number]++;
            owner = number;
        }
    }

    // 우리 팀이 칠한 칸은 다시 칠해도 주인이 그대로다. 개인전은 팀이 0이다.
    private bool IsTeammate(byte owner, byte number) =>
        owner != PlayerNumbers.None && _teams[number] != 0 && _teams[owner] == _teams[number];

    // 나간 사람은 칸이 사라져서 팀을 읽을 수 없다. 그래서 칠할 때 읽은 팀을 기억해 둔다.
    private int GetTeam(int number) =>
        RoomSlots.Instance != null && RoomSlots.Instance.TryGetSlot(number, out RoomSlot slot) ? slot.Team : _teams[number];

    private Vector3 GetCenter(int column, int row) =>
        _origin + new Vector3((column + 0.5f) * CellSize, 0f, (row + 0.5f) * CellSize);

    // 위에서 내려다봤을 때 바닥만 보이는 자리인지. 속이 빈 언덕의 안쪽도 이렇게 걸러진다. 수풀은 트리거라서 바닥으로 센다.
    private bool IsOpenFloor(Vector3 center, Collider floor)
    {
        bool hasFloor = false;
        int count = Physics.RaycastNonAlloc(center + Vector3.up * ProbeHeight, Vector3.down, _hits, ProbeHeight + 0.1f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider collider = _hits[i].collider;
            if (collider == floor) hasFloor = true;
            else if (collider is not CharacterController) return false;
        }
        return hasFloor;
    }
}
