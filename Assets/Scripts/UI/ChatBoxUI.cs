using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 대기실과 로비가 같이 쓰는 채팅창. Enter로 입력을 시작하고, 쓴 뒤 Enter로 보낸다.
/// 탭은 보는 것을, 입력칸 왼쪽 버튼은 보내는 곳을 고른다.
/// 글을 보내고 받는 곳은 RoomChatUI와 LobbyChatUI가 정한다.
/// </summary>
public abstract class ChatBoxUI : MonoBehaviour
{
    // 이보다 아래에 있으면 맨 아래를 보고 있는 것으로 친다 (0이 맨 아래, 1이 맨 위)
    private const float BottomThreshold = 0.01f;

    [Tooltip("채팅 입력칸")]
    [SerializeField] private InputField _input;

    [Tooltip("채팅 줄이 쌓이는 스크롤 영역")]
    [SerializeField] private ScrollRect _scroll;

    [Tooltip("한 줄의 원본. 꺼 두고 복사해서 쓴다")]
    [SerializeField] private Text _linePrefab;

    [Tooltip("다른 사람 채팅 글자 색")]
    [SerializeField] private Color _chatColor = Color.white;

    [Tooltip("내 채팅 글자 색")]
    [SerializeField] private Color _myColor = Color.yellow;

    [Tooltip("알림 글자 색")]
    [SerializeField] private Color _noticeColor = Color.gray;

    [Tooltip("귓속말 글자 색. 내가 보낸 것도 같다.")]
    [SerializeField] private Color _whisperColor = new(0.8f, 0.6f, 1f);

    [Tooltip("열려 있으면 Enter로 채팅을 시작하지 않는 팝업들")]
    [SerializeField] private GameObject[] _popups;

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

    private readonly Queue<(Text Text, ChatLine Line)> _lines = new();
    private int _submitFrame;
    private bool _wasPopupOpen;
    private string _allPlaceholder;
    private string _lockReason; // 입력을 막은 이유. 막지 않았으면 null
    private bool _isWhisperTab;
    private bool _isWhisperMode;

    /// <summary>지금 글을 보낼 수 있으면 true</summary>
    protected abstract bool CanSend { get; }

    /// <summary>이름 없이 쓴 귓속말을 받을 사람 (닉네임#숫자). 아직 없으면 null이다.</summary>
    protected abstract string WhisperTarget { get; }

    protected virtual void Awake()
    {
        _input.characterLimit = RoomChat.MaxLength;
        _input.onSubmit.AddListener(Submit);
        _input.onValueChanged.AddListener(UpdateLimit);
        _allTab.onClick.AddListener(() => SelectTab(false));
        _whisperTab.onClick.AddListener(() => SelectTab(true));
        _sendModeButton.onClick.AddListener(ToggleSendMode);
        _allPlaceholder = _placeholder.text;
        SelectTab(false);
    }

    /// <summary>입력칸에 "/w 닉네임#숫자 "를 채우고 입력을 시작한다. 유저 프로필의 귓속말 버튼이 부른다.</summary>
    public void StartWhisper(string tag)
    {
        _input.text = WhisperChat.CreatePrefix(tag);
        ContinueInput();
    }

    /// <summary>입력을 막고 입력칸에 이유를 보여 준다.</summary>
    protected void Lock(string reason)
    {
        _input.interactable = false;
        _sendModeButton.interactable = false;
        _lockReason = reason;
        ShowPlaceholder();
    }

    private void Update()
    {
        // 누른 버튼이 선택된 채로 남으면 Enter가 그 버튼을 또 누른다.
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected != null && selected.TryGetComponent(out Button _) && !KeepsSelection()) EventSystem.current.SetSelectedGameObject(null);

        // 팝업을 Enter로 닫으면 같은 프레임에 그 Enter가 여기로도 온다.
        bool isPopupBlocking = _wasPopupOpen;
        _wasPopupOpen = IsPopupOpen();
        isPopupBlocking |= _wasPopupOpen;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || _input.isFocused || _submitFrame == Time.frameCount || isPopupBlocking) return;
        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) _input.ActivateInputField();
    }

    // 빈칸에서 Enter를 누르면 입력을 끝낸다.
    private void Submit(string text)
    {
        _submitFrame = Time.frameCount;
        if (string.IsNullOrWhiteSpace(text) || !CanSend)
        {
            // 선택된 채로 두면 같은 Enter가 입력칸을 다시 연다.
            EventSystem.current.SetSelectedGameObject(null);
            return;
        }

        // 너무 빨리 보내서 거절되면 쓴 글을 남겨 둔다.
        if (TrySend(text, _isWhisperMode)) _input.text = string.Empty;
        ContinueInput();
    }

    /// <summary>입력칸을 열고 커서를 글 끝에 둔다.</summary>
    private void ContinueInput() => StartCoroutine(ContinueInputRoutine());

    // 입력칸은 열릴 때 글을 전부 선택한다. 남겨 둔 글이 다음 글자에 지워지지 않게 커서를 끝으로 옮긴다.
    private IEnumerator ContinueInputRoutine()
    {
        _input.ActivateInputField();
        // 입력칸은 LateUpdate에서 열린다.
        yield return new WaitForEndOfFrame();
        _input.MoveTextEnd(false);
    }

    /// <summary>글을 보낸다. 거절되면 false다.</summary>
    protected abstract bool TrySend(string text, bool isWhisperMode);

    /// <summary>골라 둔 버튼을 그대로 둬야 하면 true. Enter로 확인 버튼을 누르는 팝업이 있는 화면에서 쓴다.</summary>
    protected virtual bool KeepsSelection() => false;

    // 귓속말 탭에서는 귓속말과 알림만 보여 준다.
    private bool IsVisible(ChatLine line) => !_isWhisperTab || line.IsWhisper || line.IsNotice;

    // 보여 줄 줄을 다시 고르고 맨 아래로 간다.
    private void RefreshLines()
    {
        foreach ((Text lineText, ChatLine line) in _lines) lineText.gameObject.SetActive(IsVisible(line));
        LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.content);
        _scroll.verticalNormalizedPosition = 0f;
    }

    protected void AddLine(ChatLine line)
    {
        // 지난 채팅을 올려 보는 중이면 맨 아래로 끌고 가지 않는다.
        bool isAtBottom = _scroll.content.rect.height <= _scroll.viewport.rect.height
            || _scroll.verticalNormalizedPosition <= BottomThreshold;

        // 새 줄은 맨 아래에 들어가서 나머지를 위로 민다. 얼마나 밀렸는지 보이는 줄 중 마지막 줄로 잰다.
        Transform previousLine = FindLastVisibleLine();
        float previousY = previousLine != null ? previousLine.localPosition.y : 0f;

        Text lineText = _lines.Count < RoomChat.MaxLines
            ? Instantiate(_linePrefab, _scroll.content)
            : _lines.Dequeue().Text;
        lineText.transform.SetAsLastSibling();
        lineText.text = line.Text;
        lineText.color = GetColor(line);
        lineText.gameObject.SetActive(IsVisible(line));
        _lines.Enqueue((lineText, line));

        LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.content);
        if (isAtBottom)
        {
            _scroll.verticalNormalizedPosition = 0f;
            return;
        }
        _scroll.content.anchoredPosition += Vector2.down * (previousLine.localPosition.y - previousY);
    }

    private Transform FindLastVisibleLine()
    {
        for (int i = _scroll.content.childCount - 1; i >= 0; i--)
        {
            Transform child = _scroll.content.GetChild(i);
            if (child.gameObject.activeSelf) return child;
        }
        return null;
    }

    private Color GetColor(ChatLine line)
    {
        if (line.IsNotice) return _noticeColor;
        if (line.IsWhisper) return _whisperColor;
        return line.IsMine ? _myColor : _chatColor;
    }

    protected bool IsPopupOpen()
    {
        foreach (GameObject popup in _popups)
        {
            if (popup.activeSelf) return true;
        }
        return false;
    }

    // 받을 사람을 적는 글자는 최대 글자 수에 넣지 않는다.
    private void UpdateLimit(string text) =>
        _input.characterLimit = RoomChat.MaxLength + WhisperChat.GetPrefixLength(text);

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
    protected void ShowPlaceholder()
    {
        if (_lockReason != null) _placeholder.text = _lockReason;
        else if (!_isWhisperMode) _placeholder.text = _allPlaceholder;
        else _placeholder.text = WhisperTarget == null ? "/w 닉네임#숫자 내용" : $"{WhisperTarget}님에게";
    }
}
