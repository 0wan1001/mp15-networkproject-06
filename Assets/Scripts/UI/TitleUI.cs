using UnityEngine;
using UnityEngine.UI;

/// <summary>타이틀 화면. 게임 시작 버튼은 로그인 팝업을, 게임 종료 버튼은 종료 확인 팝업을 연다.</summary>
public class TitleUI : MonoBehaviour
{
    [Tooltip("게임 시작 버튼")]
    [SerializeField] private Button _startButton;

    [Tooltip("로그인 팝업")]
    [SerializeField] private LoginPopup _loginPopup;

    [Tooltip("게임 종료 버튼")]
    [SerializeField] private Button _quitButton;

    [Tooltip("종료 확인 팝업")]
    [SerializeField] private QuitPopup _quitPopup;

    private void Awake()
    {
        _startButton.onClick.AddListener(_loginPopup.Open);
        _quitButton.onClick.AddListener(_quitPopup.Open);
    }
}
