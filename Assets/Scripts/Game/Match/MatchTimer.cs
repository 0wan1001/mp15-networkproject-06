using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 게임 단계와 남은 시간을 관리한다. 게임 씬에 놓는다. 호스트만 단계를 바꾸고 다른 PC는 읽기만 한다.
/// 끝나는 시각만 한 번 보내고, 남은 시간은 각 PC가 서버 시각으로 계산한다.
/// </summary>
public class MatchTimer : NetworkBehaviour
{
    [Tooltip("제한 시간 데이터")]
    [SerializeField] private MatchTimeData _timeData;

    // 서버 시간 기준 (초). 값은 선언한 순서대로 도착한다.
    // 단계가 바뀌었다고 알릴 때 새 시각이 이미 와 있도록 단계보다 먼저 둔다.
    private readonly NetworkVariable<double> _endTime = new();
    private readonly NetworkVariable<GamePhase> _phase = new();

    private bool _isTimeUp;

    /// <summary>단계가 바뀌었을 때. 모든 PC에서 불린다.</summary>
    public event Action<GamePhase> OnPhaseChanged;

    /// <summary>
    /// 남은 시간이 0이 되었을 때. 호스트에서만, 플레이와 연장마다 한 번씩 불린다.
    /// 받은 쪽이 StartOvertime이나 Finish를 부른다.
    /// </summary>
    public event Action OnTimeUp;

    /// <summary>지금 단계</summary>
    public GamePhase Phase => _phase.Value;

    /// <summary>플레이나 연장 중이면 true. 공격, 스킬, 칠하기를 막을 때 읽는다.</summary>
    public bool IsPlaying => Phase == GamePhase.Playing || Phase == GamePhase.Overtime;

    /// <summary>남은 시간 (초). 플레이나 연장 중이 아니면 0이다.</summary>
    public float RemainingTime =>
        IsPlaying ? Mathf.Max(0f, (float)(_endTime.Value - NetworkManager.ServerTime.Time)) : 0f;

    public override void OnNetworkSpawn() => _phase.OnValueChanged += HandlePhaseChanged;

    public override void OnNetworkDespawn() => _phase.OnValueChanged -= HandlePhaseChanged;

    /// <summary>플레이를 시작한다. 카운트다운이 끝나면 호스트가 부른다.</summary>
    public void StartPlay(bool isTeam)
    {
        if (!IsServer || Phase != GamePhase.Countdown) return;
        StartPhase(GamePhase.Playing, _timeData.GetPlayDuration(isTeam));
    }

    /// <summary>연장전을 시작한다. 1등이 동점일 때 호스트가 부른다.</summary>
    public void StartOvertime()
    {
        if (!IsServer || Phase != GamePhase.Playing) return;
        StartPhase(GamePhase.Overtime, _timeData.OvertimeDuration);
    }

    /// <summary>게임을 끝낸다. 결과를 보낸 뒤 호스트가 부른다. 시간이 남아 있어도 끝난다.</summary>
    public void Finish()
    {
        if (!IsServer || !IsPlaying) return;
        _phase.Value = GamePhase.Finished;
    }

    private void Update()
    {
        if (!IsSpawned || !IsServer || !IsPlaying || _isTimeUp || RemainingTime > 0f) return;

        // 받은 쪽이 StartOvertime을 부르면 다시 false가 되므로 알리기 전에 바꾼다.
        _isTimeUp = true;
        OnTimeUp?.Invoke();
    }

    private void StartPhase(GamePhase phase, float duration)
    {
        _isTimeUp = false;
        _endTime.Value = NetworkManager.ServerTime.Time + duration;
        _phase.Value = phase;
    }

    private void HandlePhaseChanged(GamePhase previous, GamePhase current) => OnPhaseChanged?.Invoke(current);
}
