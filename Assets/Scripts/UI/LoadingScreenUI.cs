using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 화면을 덮는 로딩창. 검은 화면으로 어두워진 뒤, 게임으로 가거나 게임에서 나갈 때 맵 그림을 띄운다.
/// 씬을 옮길 때는 LoadingScreen이, 게임에서 나갈 때는 RoomService가 부른다.
/// NetworkManager 프리팹 아래에 있어서 접속이 끝나도 남는다.
/// </summary>
public class LoadingScreenUI : MonoBehaviour
{
    // 씬을 여느라 한 프레임이 길어져도 밝아지는 과정이 건너뛰지 않게 한다 (초).
    private const float MaxFrameTime = 0.05f;

    private const string WaitMessage = "다른 플레이어를 기다리는 중";

    [Tooltip("로딩창 캔버스. 가리지 않을 때는 끈다")]
    [SerializeField] private Canvas _canvas;

    [Tooltip("검은 화면을 포함한 전체의 투명도")]
    [SerializeField] private CanvasGroup _screen;

    [Tooltip("맵 그림과 글자의 투명도")]
    [SerializeField] private CanvasGroup _picture;

    [Tooltip("맵 그림을 넣을 곳")]
    [SerializeField] private Image _mapImage;

    [Tooltip("맵 그림. 순서가 맵 번호 1~3과 같다 (놀이공원, 채굴장, 페인트공장)")]
    [SerializeField] private Sprite[] _mapSprites;

    [Tooltip("맵 이름 글자")]
    [SerializeField] private Text _mapText;

    [Tooltip("개인전 / 팀전 글자")]
    [SerializeField] private Text _modeText;

    [Tooltip("아이템전 / 노템전 글자")]
    [SerializeField] private Text _itemText;

    [Tooltip("무엇을 하는 중인지 알려 주는 글자")]
    [SerializeField] private Text _messageText;

    [Tooltip("빙글빙글 도는 표시")]
    [SerializeField] private RectTransform _spinner;

    [Tooltip("어두워지거나 밝아지는 시간 (초, 0.05~2)")]
    [Range(0.05f, 2f)]
    [SerializeField] private float _fadeDuration = 0.3f;

    [Tooltip("나갈 때 그림이 다 뜬 뒤 더 보여 주는 시간 (초, 0~5)")]
    [Range(0f, 5f)]
    [SerializeField] private float _leaveHoldTime = 1f;

    [Tooltip("표시가 도는 속도 (도/초, 0~720)")]
    [Range(0f, 720f)]
    [SerializeField] private float _spinSpeed = 240f;

    private bool _isCovered;
    private bool _hasPicture;
    private bool _isLeaving;
    private float _leaveShownTime; // 나가는 화면이 다 뜬 채로 지난 시간 (초)

    /// <summary>게임 내내 하나만 있다. NetworkManager가 없는 테스트 씬에서는 null이다.</summary>
    public static LoadingScreenUI Instance { get; private set; }

    /// <summary>어두워지거나 밝아지는 시간 (초)</summary>
    public float FadeDuration => _fadeDuration;

    // 타이틀로 돌아오면 씬에 놓인 NetworkManager와 함께 또 생긴다. 먼저 있던 것을 쓴다.
    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;

    private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

    /// <summary>모두 함께 씬을 옮길 때 화면을 가린다. 게임으로 가는 중이면 어두워진 뒤 맵 그림을 띄운다.</summary>
    public void Cover(bool isGame)
    {
        // 나가는 중이면 방이 어디로 가든 로비가 열릴 때까지 그대로 둔다.
        if (!_isLeaving) Show(isGame, WaitMessage);
    }

    /// <summary>화면을 다시 보여 준다. 나가는 중이면 로비가 열릴 때까지 기다린다.</summary>
    public void Reveal()
    {
        if (!_isLeaving) _isCovered = false;
    }

    /// <summary>게임이나 로딩 중에 로비로 나갈 때 화면을 가린다. 로비가 열리면 저절로 보인다. 대기실에서는 가리지 않는다.</summary>
    public void CoverUntilLobby(string message)
    {
        if (!_isCovered && SceneManager.GetActiveScene().name != SceneFlow.Game) return;

        // 방장이 나간다는 신호를 받은 뒤 접속이 끊기면 두 번 불린다. 이미 보여 준 시간은 그대로 센다.
        if (!_isLeaving) _leaveShownTime = 0f;
        _isLeaving = true;
        Show(true, message);
    }

    /// <summary>나가는 화면이 다 뜨고 읽을 시간이 지날 때까지 기다린다. 나가는 화면을 띄우지 않았으면 바로 끝난다.</summary>
    public async Task WaitLeaveShownAsync()
    {
        while (_isLeaving && _leaveShownTime < _leaveHoldTime) await Task.Yield();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneFlow.Lobby) return;
        _isLeaving = false;
        _isCovered = false;
    }

    private void Show(bool hasPicture, string message)
    {
        _isCovered = true;
        _hasPicture = hasPicture && RoomService.IsInRoom;
        if (_hasPicture) ShowSettings(RoomService.Settings);
        _messageText.text = message;
        _canvas.enabled = true;
    }

    private void Update()
    {
        if (!_canvas.enabled) return;

        float step = Mathf.Min(Time.unscaledDeltaTime, MaxFrameTime) / _fadeDuration;
        _screen.alpha = Mathf.MoveTowards(_screen.alpha, _isCovered ? 1f : 0f, step);

        if (_isCovered && _screen.alpha >= 1f)
        {
            _picture.alpha = Mathf.MoveTowards(_picture.alpha, _hasPicture ? 1f : 0f, step);
        }

        if (_isLeaving && _picture.alpha >= 1f) _leaveShownTime += Time.unscaledDeltaTime;

        _spinner.Rotate(0f, 0f, -_spinSpeed * Time.unscaledDeltaTime);

        if (_isCovered || _screen.alpha > 0f) return;
        _picture.alpha = 0f;
        _canvas.enabled = false;
    }

    private void ShowSettings(RoomSettings settings)
    {
        _mapImage.sprite = _mapSprites[settings.MapNumber - 1];
        _mapText.text = RoomSettings.GetMapName(settings.MapNumber);
        _modeText.text = settings.Mode == RoomMode.Solo ? "개인전" : "팀전";
        _itemText.text = settings.HasItems ? "아이템전" : "노템전";
    }
}
