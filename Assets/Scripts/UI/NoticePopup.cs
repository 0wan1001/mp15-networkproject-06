using UnityEngine;
using UnityEngine.UI;

/// <summary>제목, 내용, 확인 버튼만 있는 안내 팝업.</summary>
public class NoticePopup : MonoBehaviour
{
    [Tooltip("제목 글자")]
    [SerializeField] private Text _titleText;

    [Tooltip("내용 글자")]
    [SerializeField] private Text _messageText;

    [Tooltip("확인 버튼. 누르면 닫힌다")]
    [SerializeField] private Button _confirmButton;

    private void Awake()
    {
        _confirmButton.onClick.AddListener(() => gameObject.SetActive(false));
    }

    /// <summary>제목과 내용을 바꾸고 팝업을 연다.</summary>
    public void Open(string title, string message)
    {
        _titleText.text = title;
        _messageText.text = message;
        gameObject.SetActive(true);
    }
}
