using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>한 번 더 묻는 팝업. 제목, 내용, 확인 버튼 글자를 바꿔 가며 쓴다. 친구 삭제와 차단이 쓴다.</summary>
public class ConfirmPopup : MonoBehaviour
{
    [Tooltip("제목 글자")]
    [SerializeField] private Text _titleText;

    [Tooltip("내용 글자")]
    [SerializeField] private Text _messageText;

    [Tooltip("확인 버튼")]
    [SerializeField] private Button _confirmButton;

    [Tooltip("확인 버튼 글자")]
    [SerializeField] private Text _confirmText;

    [Tooltip("아무것도 하지 않고 닫는 버튼들 (취소, X)")]
    [SerializeField] private Button[] _closeButtons;

    private Action _onConfirmed;

    private void Awake()
    {
        _confirmButton.onClick.AddListener(Confirm);
        foreach (Button button in _closeButtons) button.onClick.AddListener(Close);
    }

    /// <summary>팝업을 연다. 확인을 누르면 닫고 onConfirmed를 부른다.</summary>
    public void Open(string title, string message, string confirmLabel, Action onConfirmed)
    {
        _onConfirmed = onConfirmed;
        _titleText.text = title;
        _messageText.text = message;
        _confirmText.text = confirmLabel;
        gameObject.SetActive(true);
        // 엔터키가 뒤쪽 버튼에 들어가지 않게 한다. 로비에서는 엔터키로 확인도 된다.
        _confirmButton.Select();
    }

    /// <summary>아무것도 하지 않고 닫는다.</summary>
    public void Close() => gameObject.SetActive(false);

    private void Confirm()
    {
        Close();
        _onConfirmed();
    }
}
