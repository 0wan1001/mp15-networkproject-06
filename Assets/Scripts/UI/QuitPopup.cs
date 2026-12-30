using UnityEngine;
using UnityEngine.UI;

/// <summary>게임 종료 확인 팝업. 타이틀과 로비가 같이 쓴다.</summary>
public class QuitPopup : MonoBehaviour
{
    [Tooltip("게임 종료 버튼. 누르면 게임이 꺼진다")]
    [SerializeField] private Button _quitButton;

    [Tooltip("팝업을 닫는 버튼들 (취소, X)")]
    [SerializeField] private Button[] _closeButtons;

    private void Awake()
    {
        // 에디터의 Play에서는 꺼지지 않는다. 빌드한 게임에서만 꺼진다.
        _quitButton.onClick.AddListener(Application.Quit);
        foreach (Button button in _closeButtons) button.onClick.AddListener(Close);
    }

    /// <summary>팝업을 연다.</summary>
    public void Open()
    {
        gameObject.SetActive(true);
        // 엔터키가 뒤쪽 버튼에 들어가지 않게 한다. 엔터키로 종료도 된다.
        _quitButton.Select();
    }

    private void Close() => gameObject.SetActive(false);
}
