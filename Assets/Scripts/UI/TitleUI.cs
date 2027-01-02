using UnityEngine;
using UnityEngine.UI;

/// <summary>타이틀 화면. 게임 시작 버튼은 로그인 팝업을 열거나 자동으로 로그인하고, 게임 종료 버튼은 종료 확인 팝업을 연다.</summary>
public class TitleUI : MonoBehaviour
{
    [Tooltip("게임 시작 버튼")]
    [SerializeField] private Button _startButton;

    [Tooltip("게임 시작 버튼의 글자. 자동 로그인하는 동안 바뀐다")]
    [SerializeField] private Text _startText;

    [Tooltip("로그인 팝업")]
    [SerializeField] private LoginPopup _loginPopup;

    [Tooltip("자동 로그인 실패를 알리는 안내 팝업")]
    [SerializeField] private NoticePopup _noticePopup;

    [Tooltip("게임 종료 버튼")]
    [SerializeField] private Button _quitButton;

    [Tooltip("종료 확인 팝업")]
    [SerializeField] private QuitPopup _quitPopup;

    private void Awake()
    {
        _startButton.onClick.AddListener(StartGame);
        _quitButton.onClick.AddListener(_quitPopup.Open);
    }

    // Firebase 예외는 PlayerAccount가 결과 값으로 바꿔 주므로 여기서 다시 잡지 않는다.
    private async void StartGame()
    {
        if (!PlayerAccount.IsAutoLoginOn)
        {
            _loginPopup.Open();
            return;
        }

        string startLabel = _startText.text;
        _startButton.interactable = false;
        _startText.text = "로그인 중...";
        AccountResult result = await PlayerAccount.LogInAutomaticallyAsync();
        if (this == null) return;

        if (result == AccountResult.Success)
        {
            SceneFlow.LoadLocal(SceneFlow.Lobby);
            return;
        }
        _startText.text = startLabel;
        _startButton.interactable = true;
        _noticePopup.Open("자동 로그인 실패", PlayerAccount.GetMessage(result), _loginPopup.Open);
    }
}
