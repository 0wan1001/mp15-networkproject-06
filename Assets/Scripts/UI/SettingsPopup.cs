using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 환경 설정 팝업. 탭을 바꾸고 닫는다. 로비, 대기실, 게임이 같이 쓸 프리팹이다.
/// 볼륨, 해상도 같은 설정 항목과 되돌리기, 적용 버튼은 아직 모양만 있다.
/// </summary>
public class SettingsPopup : MonoBehaviour
{
    [Tooltip("왼쪽 탭 버튼 (소리, 화면, 플레이 순서)")]
    [SerializeField] private Button[] _tabButtons;

    [Tooltip("탭 버튼의 아이콘. 탭 버튼과 같은 순서")]
    [SerializeField] private Image[] _tabIcons;

    [Tooltip("탭 버튼의 글자. 탭 버튼과 같은 순서")]
    [SerializeField] private Text[] _tabLabels;

    [Tooltip("탭마다 보여 줄 내용. 탭 버튼과 같은 순서")]
    [SerializeField] private GameObject[] _pages;

    [Tooltip("고른 탭의 그림")]
    [SerializeField] private Sprite _selectedSprite;

    [Tooltip("고르지 않은 탭의 그림")]
    [SerializeField] private Sprite _normalSprite;

    [Tooltip("고른 탭의 아이콘과 글자 색")]
    [SerializeField] private Color _selectedColor;

    [Tooltip("고르지 않은 탭의 아이콘과 글자 색")]
    [SerializeField] private Color _normalColor;

    [Tooltip("왼쪽 아래 빨간 버튼. 게임에서는 게임 나가기다")]
    [SerializeField] private Button _exitButton;

    [Tooltip("팝업을 닫는 X 버튼")]
    [SerializeField] private Button _closeButton;

    /// <summary>왼쪽 아래 빨간 버튼을 눌렀을 때. 팝업을 연 화면이 듣고 확인창을 띄운다.</summary>
    public event Action OnExitClicked;

    /// <summary>팝업이 열려 있으면 true</summary>
    public bool IsOpen => gameObject.activeSelf;

    private void Awake()
    {
        for (int i = 0; i < _tabButtons.Length; i++)
        {
            int index = i;
            _tabButtons[i].onClick.AddListener(() => ShowTab(index));
        }
        _exitButton.onClick.AddListener(() => OnExitClicked?.Invoke());
        _closeButton.onClick.AddListener(Close);
    }

    /// <summary>첫 번째 탭으로 팝업을 연다.</summary>
    public void Open()
    {
        ShowTab(0);
        gameObject.SetActive(true);
    }

    /// <summary>팝업을 닫는다.</summary>
    public void Close() => gameObject.SetActive(false);

    private void ShowTab(int index)
    {
        for (int i = 0; i < _tabButtons.Length; i++)
        {
            bool isSelected = i == index;
            Color color = isSelected ? _selectedColor : _normalColor;
            _tabButtons[i].image.sprite = isSelected ? _selectedSprite : _normalSprite;
            _tabIcons[i].color = color;
            _tabLabels[i].color = color;
            _pages[i].SetActive(isSelected);
        }
    }
}
