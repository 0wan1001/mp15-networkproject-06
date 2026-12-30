using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면을 덮는 로딩창. 검은 화면으로 어두워진 뒤, 게임으로 갈 때만 맵 그림을 띄운다.
/// 가리고 보이는 때는 LoadingScreen이 정한다. 평소에는 꺼져 있다.
/// </summary>
public class LoadingScreenUI : MonoBehaviour
{
    // 씬을 여느라 한 프레임이 길어져도 밝아지는 과정이 건너뛰지 않게 한다 (초).
    private const float MaxFrameTime = 0.05f;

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

    [Tooltip("빙글빙글 도는 표시")]
    [SerializeField] private RectTransform _spinner;

    [Tooltip("어두워지거나 밝아지는 시간 (초, 0.05~2)")]
    [Range(0.05f, 2f)]
    [SerializeField] private float _fadeDuration = 0.3f;

    [Tooltip("표시가 도는 속도 (도/초, 0~720)")]
    [Range(0f, 720f)]
    [SerializeField] private float _spinSpeed = 240f;

    private bool _isCovered;
    private bool _hasPicture;

    /// <summary>어두워지거나 밝아지는 시간 (초)</summary>
    public float FadeDuration => _fadeDuration;

    /// <summary>화면을 가린다. 게임으로 가는 중이면 어두워진 뒤 맵 그림을 띄운다.</summary>
    public void Cover(bool isGame)
    {
        _isCovered = true;
        _hasPicture = isGame && RoomService.IsInRoom;
        if (_hasPicture) ShowSettings(RoomService.Settings);
        gameObject.SetActive(true);
    }

    /// <summary>화면을 다시 보여 준다.</summary>
    public void Reveal() => _isCovered = false;

    private void Update()
    {
        float step = Mathf.Min(Time.unscaledDeltaTime, MaxFrameTime) / _fadeDuration;
        _screen.alpha = Mathf.MoveTowards(_screen.alpha, _isCovered ? 1f : 0f, step);

        if (_isCovered && _screen.alpha >= 1f)
        {
            _picture.alpha = Mathf.MoveTowards(_picture.alpha, _hasPicture ? 1f : 0f, step);
        }

        _spinner.Rotate(0f, 0f, -_spinSpeed * Time.unscaledDeltaTime);

        if (_isCovered || _screen.alpha > 0f) return;
        _picture.alpha = 0f;
        gameObject.SetActive(false);
    }

    private void ShowSettings(RoomSettings settings)
    {
        _mapImage.sprite = _mapSprites[settings.MapNumber - 1];
        _mapText.text = RoomSettings.GetMapName(settings.MapNumber);
        _modeText.text = settings.Mode == RoomMode.Solo ? "개인전" : "팀전";
        _itemText.text = settings.HasItems ? "아이템전" : "노템전";
    }
}
