using UnityEngine;
using UnityEngine.UI;

/// <summary>게임 시작 전에 화면 가운데 띠로 3, 2, 1을 보여 준다. 시작하면 숨긴다.</summary>
public class MatchCountdownUI : MonoBehaviour
{
    [Tooltip("단계와 남은 시간")]
    [SerializeField] private MatchTimer _timer;

    [Tooltip("카운트다운 띠. 세는 동안에만 켠다")]
    [SerializeField] private GameObject _band;

    [Tooltip("숫자 글자")]
    [SerializeField] private Text _numberText;

    [Tooltip("이기는 방법 글자")]
    [SerializeField] private Text _goalText;

    [Tooltip("개인전 문구")]
    [SerializeField] private string _soloGoal = "가장 많이 칠한 사람이 이겨요!";

    [Tooltip("팀전 문구")]
    [SerializeField] private string _teamGoal = "더 많이 칠한 팀이 이겨요!";

    private int _shownNumber;

    private void Update()
    {
        // 3이 1초 동안 보이게 올림한다. 방을 나가는 중이면 숨긴다.
        int number = _timer.IsSpawned && RoomService.IsInRoom ? Mathf.CeilToInt(_timer.CountdownTime) : 0;
        if (number == _shownNumber) return;

        _shownNumber = number;
        _band.SetActive(number > 0);
        if (number == 0) return;

        _numberText.text = number.ToString();
        _goalText.text = RoomService.Settings.Mode == RoomMode.Team ? _teamGoal : _soloGoal;
    }
}
