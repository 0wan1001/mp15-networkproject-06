using UnityEngine;
using UnityEngine.UI;

/// <summary>타이틀 화면. 게임 시작 버튼이 로그인 팝업을 연다.</summary>
public class TitleUI : MonoBehaviour
{
    [Tooltip("게임 시작 버튼")]
    [SerializeField] private Button _startButton;

    [Tooltip("로그인 팝업")]
    [SerializeField] private LoginPopup _loginPopup;

    private void Awake()
    {
        _startButton.onClick.AddListener(_loginPopup.Open);
    }
}
