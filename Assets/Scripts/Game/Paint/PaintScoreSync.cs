using Unity.Netcode;
using UnityEngine;

/// <summary>호스트가 센 칸 수를 모두에게 보낸다. PaintScore와 같은 오브젝트에 붙인다.</summary>
[RequireComponent(typeof(PaintScore))]
public class PaintScoreSync : NetworkBehaviour
{
    private const float SendInterval = 0.5f; // 초. 09-네트워크-동기화-명세.md

    private readonly NetworkVariable<int> _paintableCellCount = new();

    // 플레이어 번호 순서 (0번 자리가 1번 플레이어)
    private readonly NetworkList<int> _cellCounts = new();

    private PaintScore _score;
    private float _nextSendTime;

    /// <summary>칠할 수 있는 전체 칸 수 (= 100%). 아직 안 왔으면 0이다.</summary>
    public int PaintableCellCount => _paintableCellCount.Value;

    /// <summary>플레이어 번호(1~4)가 칠한 칸 수</summary>
    public int GetCellCount(int number) => number <= _cellCounts.Count ? _cellCounts[number - 1] : 0;

    private void Awake() => _score = GetComponent<PaintScore>();

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;
        for (int i = 0; i < PlayerNumbers.MaxPlayers; i++) _cellCounts.Add(0);
    }

    private void Update()
    {
        if (!IsSpawned || !IsServer || Time.time < _nextSendTime) return;

        _nextSendTime = Time.time + SendInterval;
        _paintableCellCount.Value = _score.PaintableCellCount;
        for (int number = 1; number <= PlayerNumbers.MaxPlayers; number++)
        {
            int count = _score.GetScore(number);
            if (_cellCounts[number - 1] != count) _cellCounts[number - 1] = count;
        }
    }
}
