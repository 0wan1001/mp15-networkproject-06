using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 맞은 칸 수와 기절, 무적을 관리한다. 호스트만 값을 바꾸고 다른 PC는 읽기만 한다.
/// </summary>
public class PlayerHitState : NetworkBehaviour
{
    private const int NoTeam = 0; // 개인전

    [Tooltip("칸 수, 기절 시간, 무적 시간을 담은 규칙 데이터")]
    [SerializeField] private HitRuleData _hitRule;

    private readonly NetworkVariable<int> _gauge = new();
    private readonly NetworkVariable<HitPhase> _phase = new();
    // 서버 시간 기준 (초). 모든 PC가 같은 시각에 끝난다고 계산할 수 있다.
    private readonly NetworkVariable<double> _phaseEndTime = new();

    /// <summary>지금 맞은 칸 수. 기절 중에는 꽉 찬 값이고, 깨어날 때 0이 된다.</summary>
    public int Gauge => _gauge.Value;

    /// <summary>기절 중이면 true. 이동, 공격, 스킬을 막을 때 읽는다.</summary>
    public bool IsStunned => _phase.Value == HitPhase.Stunned;

    /// <summary>무적이면 true. 맞은 직후와 기절에서 깨어난 직후다. 깜빡임 표시가 읽는다.</summary>
    public bool IsInvincible => _phase.Value == HitPhase.Invincible;

    /// <summary>맞았을 때 호스트에서 때린 사람의 플레이어 번호로 부른다. 같은 팀이면 무시한다. 기본 공격과 스킬이 같이 쓴다.</summary>
    public void TakeHit(int attackerNumber)
    {
        if (!IsServer) return;
        if (_phase.Value != HitPhase.Normal) return;
        if (IsTeammate(attackerNumber)) return;

        _gauge.Value++;
        if (_gauge.Value >= _hitRule.MaxGauge)
            StartPhase(HitPhase.Stunned, _hitRule.StunDuration);
        else
            StartPhase(HitPhase.Invincible, _hitRule.InvincibleDuration);
    }

    /// <summary>화면에 보여 줄 칸 수. 기절 중에는 남은 시간만큼 줄어들어, 깨어날 때 0이 된다.</summary>
    public int ShownGauge
    {
        get
        {
            if (!IsStunned) return _gauge.Value;

            float remaining = (float)(_phaseEndTime.Value - NetworkManager.ServerTime.Time);
            int count = Mathf.CeilToInt(remaining / _hitRule.StunDuration * _hitRule.MaxGauge);
            return Mathf.Clamp(count, 0, _hitRule.MaxGauge);
        }
    }

    private void Update()
    {
        if (!IsServer || _phase.Value == HitPhase.Normal) return;
        if (NetworkManager.ServerTime.Time < _phaseEndTime.Value) return;

        if (_phase.Value == HitPhase.Stunned)
        {
            _gauge.Value = 0;
            StartPhase(HitPhase.Invincible, _hitRule.InvincibleDuration);
        }
        else
        {
            _phase.Value = HitPhase.Normal;
        }
    }

    /// <summary>그 플레이어 번호가 같은 팀이면 true. 개인전이면 늘 false다. 수풀 숨기도 쓴다.</summary>
    public bool IsTeammate(int attackerNumber)
    {
        // 테스트 씬에는 대기실 정보가 없다.
        RoomSlots slots = RoomSlots.Instance;
        if (slots == null) return false;

        int myNumber = PlayerNumbers.Instance.GetNumber(OwnerClientId);
        return slots.TryGetSlot(attackerNumber, out RoomSlot attacker)
            && slots.TryGetSlot(myNumber, out RoomSlot me)
            && attacker.Team != NoTeam
            && attacker.Team == me.Team;
    }

    private void StartPhase(HitPhase phase, float duration)
    {
        _phase.Value = phase;
        _phaseEndTime.Value = NetworkManager.ServerTime.Time + duration;
    }
}
