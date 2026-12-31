using UnityEngine;
using UnityEngine.UI;

/// <summary>회원가입 팝업. 성공하면 안내한 뒤 로비로 가고, 실패하면 이유를 보여 준다. LoginPopup이 연다.</summary>
public class SignUpPopup : MonoBehaviour
{
    [Tooltip("팝업 전체. 처리 중에 버튼을 한꺼번에 잠근다")]
    [SerializeField] private CanvasGroup _group;

    [Tooltip("이메일 입력칸")]
    [SerializeField] private InputField _emailInput;

    [Tooltip("비밀번호 입력칸")]
    [SerializeField] private InputField _passwordInput;

    [Tooltip("비밀번호 확인 입력칸")]
    [SerializeField] private InputField _passwordConfirmInput;

    [Tooltip("닉네임 입력칸")]
    [SerializeField] private InputField _nicknameInput;

    [Tooltip("가입 버튼")]
    [SerializeField] private Button _signUpButton;

    [Tooltip("취소 버튼과 닫기 버튼. 둘 다 로그인 팝업으로 돌아간다")]
    [SerializeField] private Button[] _closeButtons;

    [Tooltip("처리 중 글자")]
    [SerializeField] private Text _statusText;

    [Tooltip("가입 완료와 실패를 알리는 안내 팝업")]
    [SerializeField] private NoticePopup _noticePopup;

    private InputTabMover _tabMover;

    private void Awake()
    {
        _tabMover = new InputTabMover(_emailInput, _passwordInput, _passwordConfirmInput, _nicknameInput);
        _nicknameInput.characterLimit = PlayerAccount.MaxNicknameLength;
        _signUpButton.onClick.AddListener(SignUp);
        foreach (Button button in _closeButtons) button.onClick.AddListener(() => gameObject.SetActive(false));
    }

    private void Update() => _tabMover.Update();

    /// <summary>입력칸을 비우고 팝업을 연다.</summary>
    public void Open()
    {
        _emailInput.text = string.Empty;
        _passwordInput.text = string.Empty;
        _passwordConfirmInput.text = string.Empty;
        _nicknameInput.text = string.Empty;
        _statusText.text = string.Empty;
        gameObject.SetActive(true);
        _emailInput.Select();
    }

    // Firebase 예외는 PlayerAccount가 결과 값으로 바꿔 주므로 여기서 다시 잡지 않는다.
    private async void SignUp()
    {
        _group.interactable = false;
        _statusText.text = "가입 중...";
        AccountResult result = await PlayerAccount.SignUpAsync(
            _emailInput.text, _passwordInput.text, _passwordConfirmInput.text, _nicknameInput.text);
        if (this == null) return;

        _statusText.text = string.Empty;
        _group.interactable = true;
        if (result == AccountResult.Success)
        {
            _noticePopup.Open("가입 완료", "로비로 이동합니다",
                () => SceneFlow.LoadLocal(SceneFlow.Lobby));
            return;
        }
        _noticePopup.Open("회원가입 실패", PlayerAccount.GetMessage(result));
    }
}
