using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 결과창에서 [확인]한 사람을 세고 모두 함께 대기실로 돌아간다. 게임 씬에 놓는다.
/// 전원이 확인하거나 시간이 지나면 호스트가 옮긴다. 규칙은 Docs/Design/10-방-접속-명세.md 6번
/// </summary>
public class MatchReturn : NetworkBehaviour
{
    [Tooltip("제한 시간 데이터. 결과창에서 기다리는 시간이 들어 있다")]
    [SerializeField] private MatchTimeData _timeData;

    [Tooltip("결과를 보내 주는 오브젝트. 결과가 오면 기다리기 시작한다")]
    [SerializeField] private MatchResult _result;

    private readonly NetworkVariable<int> _confirmedCount = new();

    // 호스트만 쓴다. 확인한 사람의 접속 ID
    private readonly HashSet<ulong> _confirmedIds = new();
    private bool _isWaiting;
    private float _returnTime; // 이 시각이 되면 돌아간다 (Time.time 기준, 초)

    /// <summary>확인한 사람 수 (명). 나간 사람은 빠진다.</summary>
    public int ConfirmedCount => _confirmedCount.Value;

    private void OnEnable() => _result.OnResultReceived += StartWaiting;

    private void OnDisable() => _result.OnResultReceived -= StartWaiting;

    /// <summary>결과를 다 봤다고 호스트에게 알린다. 결과창의 [확인]이 부른다.</summary>
    public void Confirm() => ConfirmRpc();

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void ConfirmRpc(RpcParams rpcParams = default)
    {
        if (_isWaiting) _confirmedIds.Add(rpcParams.Receive.SenderClientId);
    }

    private void StartWaiting(ResultRow[] rows, bool isTeam)
    {
        if (!IsServer) return;
        _isWaiting = true;
        _returnTime = Time.time + _timeData.ResultDuration;
    }

    private void Update()
    {
        // 호스트가 방을 나가는 중이면 참가자가 먼저 끊겨서 전원이 확인한 것처럼 보인다.
        if (!_isWaiting || !IsSpawned || !RoomService.IsInRoom) return;

        // 기다리는 동안 누가 나갈 수 있어서 지금 접속한 사람만 센다.
        IReadOnlyList<ulong> clientIds = NetworkManager.ConnectedClientsIds;
        int count = 0;
        for (int i = 0; i < clientIds.Count; i++)
        {
            if (_confirmedIds.Contains(clientIds[i])) count++;
        }
        _confirmedCount.Value = count;

        if (count < clientIds.Count && Time.time < _returnTime) return;
        _isWaiting = false;
        SceneFlow.LoadForEveryone(SceneFlow.Room);
        _ = RoomService.OpenEntryAsync();
    }
}
