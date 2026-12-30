using UnityEngine;
using UnityEngine.UI;

/// <summary>게임 화면 위쪽의 남은 시간. 얼마 안 남으면 빨간색이 되고, 더 줄면 흔들린다.</summary>
public class MatchTimeUI : MonoBehaviour
{
    private const int SecondsPerMinute = 60;

    [Tooltip("단계와 남은 시간")]
    [SerializeField] private MatchTimer _timer;

    [Tooltip("시간 판. 카운트다운부터 끝날 때까지 켠다")]
    [SerializeField] private RectTransform _panel;

    [Tooltip("시간 판 그림")]
    [SerializeField] private Image _panelImage;

    [Tooltip("시간 글자 (분:초)")]
    [SerializeField] private Text _timeText;

    [Tooltip("시간 판 위의 연장 글자. 연장 중에만 켠다. 판과 같이 흔들리지 않게 판 밖에 둔다")]
    [SerializeField] private GameObject _overtimeLabel;

    [Tooltip("연장 중에 시간 판을 내리는 거리. 위에 연장 글자가 들어갈 자리다 (UI 픽셀, 0~100)")]
    [Range(0f, 100f)]
    [SerializeField] private float _overtimeDrop = 48f;

    [Tooltip("평소 시간 판 그림")]
    [SerializeField] private Sprite _normalSprite;

    [Tooltip("얼마 안 남았을 때 시간 판 그림")]
    [SerializeField] private Sprite _warningSprite;

    [Tooltip("이 시간부터 빨간색 (초, 1~120)")]
    [Range(1, 120)]
    [SerializeField] private int _warningTime = 30;

    [Tooltip("이 시간부터 흔들림 (초, 0~60)")]
    [Range(0, 60)]
    [SerializeField] private int _shakeTime = 10;

    [Tooltip("흔들리는 크기 (UI 픽셀, 0~20)")]
    [Range(0f, 20f)]
    [SerializeField] private float _shakeSize = 4f;

    private Vector2 _panelPosition;
    private GamePhase _shownPhase;
    private int _shownSeconds;

    private void Awake() => _panelPosition = _panel.anchoredPosition;

    private void Update()
    {
        // 접속이 끝나면 서버 시각을 믿을 수 없어서 숨긴다.
        bool isPlaying = _timer.IsSpawned && _timer.IsPlaying;
        bool isOvertime = isPlaying && _timer.Phase == GamePhase.Overtime;
        bool isCountdown = _timer.IsSpawned && RoomService.IsInRoom && _timer.CountdownTime > 0f;
        _panel.gameObject.SetActive(isPlaying || isCountdown);
        _overtimeLabel.SetActive(isOvertime);
        if (!isPlaying && !isCountdown) return;

        // 0:01이 1초 동안 보인 뒤 0:00이 되게 올림한다.
        // 카운트다운 중에는 아직 줄지 않은 전체 시간을 보여 준다.
        int seconds = Mathf.CeilToInt(isPlaying
            ? _timer.RemainingTime
            : _timer.GetPlayDuration(RoomService.Settings.Mode == RoomMode.Team));
        bool isShaking = seconds > 0 && seconds <= _shakeTime;
        Vector2 position = isOvertime ? _panelPosition + Vector2.down * _overtimeDrop : _panelPosition;
        _panel.anchoredPosition = isShaking ? position + Random.insideUnitCircle * _shakeSize : position;

        if (seconds == _shownSeconds && _timer.Phase == _shownPhase) return;
        _shownSeconds = seconds;
        _shownPhase = _timer.Phase;

        _timeText.text = $"{seconds / SecondsPerMinute}:{seconds % SecondsPerMinute:00}";
        _panelImage.sprite = seconds <= _warningTime ? _warningSprite : _normalSprite;
    }
}
