using UnityEngine;
using UnityEngine.UI;

/// <summary>로그인 팝업. 성공하면 로비로 가고, 실패하면 안내 팝업으로 이유를 보여 준다. TitleUI가 연다.</summary>
public class LoginPopup : MonoBehaviour
{
    [Tooltip("팝업 전체. 처리 중에 버튼을 한꺼번에 잠근다")]
    [SerializeField] private CanvasGroup _group;

    [Tooltip("이메일 입력칸")]
    [SerializeField] private InputField _emailInput;

    [Tooltip("비밀번호 입력칸")]
    [SerializeField] private InputField _passwordInput;

    [Tooltip("로그인 버튼")]
    [SerializeField] private Button _loginButton;

    [Tooltip("회원가입 버튼")]
    [SerializeField] private Button _signUpButton;

    [Tooltip("닫기 버튼")]
    [SerializeField] private Button _closeButton;

    [Tooltip("처리 중 글자")]
    [SerializeField] private Text _statusText;

    [Tooltip("회원가입 팝업")]
    [SerializeField] private SignUpPopup _signUpPopup;

    [Tooltip("로그인 실패를 알리는 안내 팝업")]
    [SerializeField] private NoticePopup _noticePopup;

    private void Awake()
    {
        _loginButton.onClick.AddListener(LogIn);
        _emailInput.onSubmit.AddListener(_ => LogIn());
        _passwordInput.onSubmit.AddListener(_ => LogIn());
        _signUpButton.onClick.AddListener(_signUpPopup.Open);
        _closeButton.onClick.AddListener(() => gameObject.SetActive(false));
    }

    /// <summary>입력칸을 비우고 팝업을 연다.</summary>
    public void Open()
    {
        _emailInput.text = string.Empty;
        _passwordInput.text = string.Empty;
        _statusText.text = string.Empty;
        gameObject.SetActive(true);
        _emailInput.Select();
    }

    // Firebase 예외는 PlayerAccount가 결과 값으로 바꿔 주므로 여기서 다시 잡지 않는다.
    private async void LogIn()
    {
        // 엔터키는 버튼 잠금과 상관없이 들어온다.
        if (!_group.interactable) return;

        _group.interactable = false;
        _statusText.text = "로그인 중...";
        AccountResult result = await PlayerAccount.LogInAsync(_emailInput.text, _passwordInput.text);
        if (this == null) return;

        if (result == AccountResult.Success)
        {
            SceneFlow.LoadLocal(SceneFlow.Lobby);
            return;
        }
        _statusText.text = string.Empty;
        _group.interactable = true;
        _noticePopup.Open("로그인 실패", PlayerAccount.GetMessage(result));
    }
}
