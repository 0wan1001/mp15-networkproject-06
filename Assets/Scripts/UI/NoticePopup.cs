using System;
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

    private Action _onConfirmed;

    private void Awake()
    {
        _confirmButton.onClick.AddListener(Confirm);
    }

    /// <summary>제목과 내용을 바꾸고 팝업을 연다. 확인을 누른 뒤에 할 일이 있으면 onConfirmed로 넘긴다.</summary>
    public void Open(string title, string message, Action onConfirmed = null)
    {
        _onConfirmed = onConfirmed;
        _titleText.text = title;
        _messageText.text = message;
        gameObject.SetActive(true);
        // 뒤쪽 입력칸에 엔터키가 들어가지 않게 한다. 엔터키로 확인도 된다.
        _confirmButton.Select();
    }

    private void Confirm()
    {
        gameObject.SetActive(false);
        _onConfirmed?.Invoke();
    }
}
