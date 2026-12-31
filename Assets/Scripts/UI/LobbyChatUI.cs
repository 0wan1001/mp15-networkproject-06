using UnityEngine;
using UnityEngine.UI;

/// <summary>로비 채팅창. 탭은 보는 것을, 입력칸 왼쪽 버튼은 보내는 곳을 고른다. 로그인하지 않았으면 입력칸을 막고 이유를 보여 준다.</summary>
[RequireComponent(typeof(LobbyChat))]
public class LobbyChatUI : ChatBoxUI
{
    [Tooltip("입력칸이 비었을 때 보이는 안내 글자")]
    [SerializeField] private Text _placeholder;

    [Header("탭")]
    [Tooltip("전체 탭. 전체 채팅과 귓속말을 모두 보여 준다")]
    [SerializeField] private Button _allTab;

    [Tooltip("귓속말 탭. 귓속말과 알림만 보여 준다")]
    [SerializeField] private Button _whisperTab;

    [Tooltip("고른 탭 그림")]
    [SerializeField] private Sprite _selectedTab;

    [Tooltip("고르지 않은 탭 그림")]
    [SerializeField] private Sprite _normalTab;

    [Tooltip("고른 탭 글자 색")]
    [SerializeField] private Color _selectedTabColor = Color.white;

    [Tooltip("고르지 않은 탭 글자 색")]
    [SerializeField] private Color _normalTabColor = Color.gray;

    [Header("보내는 곳")]
    [Tooltip("입력칸 왼쪽 버튼. 누를 때마다 전체와 귓속말이 바뀐다")]
    [SerializeField] private Button _sendModeButton;

    [Tooltip("보내는 곳이 전체일 때 버튼 색")]
    [SerializeField] private Color _allModeColor = Color.white;

    [Tooltip("보내는 곳이 귓속말일 때 버튼 색")]
    [SerializeField] private Color _whisperModeColor = new(0.8f, 0.6f, 1f);

    private LobbyChat _chat;
    private string _allPlaceholder;
    private bool _isWhisperTab;
    private bool _isWhisperMode;

    protected override bool CanSend => _chat.IsConnected;

    protected override void Awake()
    {
        base.Awake();
        _chat = GetComponent<LobbyChat>();
        _chat.OnLineAdded += AddLine;
        _chat.OnWhisperTargetChanged += ShowPlaceholder;
        _allTab.onClick.AddListener(() => SelectTab(false));
        _whisperTab.onClick.AddListener(() => SelectTab(true));
        _sendModeButton.onClick.AddListener(ToggleSendMode);
        Input.onValueChanged.AddListener(UpdateLimit);
        _allPlaceholder = _placeholder.text;
        if (PlayerAccount.UserId == null)
        {
            Input.interactable = false;
            _sendModeButton.interactable = false;
            _allPlaceholder = "로그인해야 채팅할 수 있어요";
        }
        SelectTab(false);
    }

    private void OnDestroy()
    {
        _chat.OnLineAdded -= AddLine;
        _chat.OnWhisperTargetChanged -= ShowPlaceholder;
    }

    /// <summary>입력칸에 "/w 닉네임#숫자 "를 채우고 입력을 시작한다. 유저 프로필의 귓속말 버튼이 부른다.</summary>
    public void StartWhisper(string tag)
    {
        Input.text = LobbyChat.CreateWhisperPrefix(tag);
        ContinueInput();
    }

    protected override bool TrySend(string text) => _chat.TrySend(text, _isWhisperMode);

    protected override bool IsVisible(ChatLine line) => !_isWhisperTab || line.IsWhisper || line.IsNotice;

    // 종료 확인창과 되돌리기 확인창은 Enter로도 누를 수 있다.
    protected override bool KeepsSelection() => IsPopupOpen();

    // 받을 사람을 적는 글자는 최대 글자 수에 넣지 않는다.
    private void UpdateLimit(string text) =>
        Input.characterLimit = RoomChat.MaxLength + LobbyChat.GetWhisperPrefixLength(text);

    private void SelectTab(bool isWhisperTab)
    {
        _isWhisperTab = isWhisperTab;
        ShowTab(_allTab, !isWhisperTab);
        ShowTab(_whisperTab, isWhisperTab);
        // 보던 것과 다른 곳으로 글이 가지 않게 보내는 곳도 탭에 맞춘다.
        SetSendMode(isWhisperTab);
        RefreshLines();
    }

    // 쓰던 글은 그대로 두고 이어서 쓰게 한다.
    private void ToggleSendMode()
    {
        SetSendMode(!_isWhisperMode);
        ContinueInput();
    }

    private void SetSendMode(bool isWhisperMode)
    {
        _isWhisperMode = isWhisperMode;
        _sendModeButton.image.color = isWhisperMode ? _whisperModeColor : _allModeColor;
        _sendModeButton.GetComponentInChildren<Text>().text = isWhisperMode ? "귓속말" : "전체";
        ShowPlaceholder();
    }

    private void ShowTab(Button tab, bool isSelected)
    {
        tab.image.sprite = isSelected ? _selectedTab : _normalTab;
        tab.GetComponentInChildren<Text>().color = isSelected ? _selectedTabColor : _normalTabColor;
    }

    // 보내는 곳이 귓속말이면 이름 없이 쓴 글이 누구에게 가는지 보여 준다.
    private void ShowPlaceholder()
    {
        if (!_isWhisperMode || PlayerAccount.UserId == null) _placeholder.text = _allPlaceholder;
        else _placeholder.text = _chat.WhisperTarget == null ? "/w 닉네임#숫자 내용" : $"{_chat.WhisperTarget}님에게";
    }
}
