using UnityEngine;

/// <summary>
/// 한 판의 제한 시간을 담는 데이터 에셋.
/// 수치는 Docs/Design/00-게임-개요.md를 따른다.
/// </summary>
[CreateAssetMenu(fileName = "MatchTime", menuName = "Game/Match Time Data")]
public class MatchTimeData : ScriptableObject
{
    [Tooltip("개인전 시간 (초, 1~600)")]
    [Range(1f, 600f)]
    [SerializeField] private float _soloDuration = 180f;

    [Tooltip("팀전 시간 (초, 1~600)")]
    [Range(1f, 600f)]
    [SerializeField] private float _teamDuration = 300f;

    [Tooltip("연장전 시간 (초, 1~600)")]
    [Range(1f, 600f)]
    [SerializeField] private float _overtimeDuration = 60f;

    [Tooltip("결과창에서 확인을 기다리는 시간. 지나면 모두 대기실로 간다 (초, 1~120)")]
    [Range(1f, 120f)]
    [SerializeField] private float _resultDuration = 15f;

    /// <summary>연장전 시간 (초)</summary>
    public float OvertimeDuration => _overtimeDuration;

    /// <summary>결과창에서 확인을 기다리는 시간 (초)</summary>
    public float ResultDuration => _resultDuration;

    /// <summary>모드에 맞는 한 판의 시간 (초)</summary>
    public float GetPlayDuration(bool isTeam) => isTeam ? _teamDuration : _soloDuration;
}
