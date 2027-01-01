using UnityEngine;
using UnityEngine.UI;

/// <summary>로그인 팝업. 성공하면 로비로 가고, 실패하면 안내 팝업으로 이유를 보여 준다. TitleUI가 연다.</summary>
public class LoginPopup : MonoBehaviour
{
    private const string EmailKey = "LoginEmail"; // PlayerPrefs. 저장한 이메일. 이 PC에만 남는다

    [Tooltip("팝업 전체. 처리 중에 버튼을 한꺼번에 잠근다")]
    [SerializeField] private CanvasGroup _group;

    [Tooltip("이메일 입력칸")]
    [SerializeField] private InputField _emailInput;

    [Tooltip("비밀번호 입력칸")]
    [SerializeField] private InputField _passwordInput;

    [Tooltip("이메일 저장 체크 칸")]
    [SerializeField] private Toggle _saveEmailToggle;

    [Tooltip("자동 로그인 체크 칸")]
    [SerializeField] private Toggle _autoLoginToggle;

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

    private InputTabMover _tabMover;

    private void Awake()
    {
        _tabMover = new InputTabMover(_emailInput, _passwordInput);
        _loginButton.onClick.AddListener(LogIn);
        _emailInput.onSubmit.AddListener(_ => LogIn());
        _passwordInput.onSubmit.AddListener(_ => LogIn());
        _signUpButton.onClick.AddListener(_signUpPopup.Open);
        _closeButton.onClick.AddListener(() => gameObject.SetActive(false));
    }

    private void Update() => _tabMover.Update();

    /// <summary>입력칸을 비우고 팝업을 연다. 저장한 이메일이 있으면 채워 둔다.</summary>
    public void Open()
    {
        string savedEmail = PlayerPrefs.GetString(EmailKey);
        bool hasSavedEmail = savedEmail.Length > 0;
        _emailInput.text = savedEmail;
        _saveEmailToggle.isOn = hasSavedEmail;
        _autoLoginToggle.isOn = PlayerAccount.IsAutoLoginOn;
        _passwordInput.text = string.Empty;
        _statusText.text = string.Empty;
        gameObject.SetActive(true);
        (hasSavedEmail ? _passwordInput : _emailInput).Select();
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
            SaveEmail();
            PlayerAccount.SetAutoLogin(_autoLoginToggle.isOn);
            SceneFlow.LoadLocal(SceneFlow.Lobby);
            return;
        }
        _statusText.text = string.Empty;
        _group.interactable = true;
        _noticePopup.Open("로그인 실패", PlayerAccount.GetMessage(result));
    }

    // 체크를 껐으면 전에 저장한 이메일도 지운다.
    private void SaveEmail()
    {
        if (_saveEmailToggle.isOn) PlayerPrefs.SetString(EmailKey, _emailInput.text.Trim());
        else PlayerPrefs.DeleteKey(EmailKey);
        PlayerPrefs.Save();
    }
}
