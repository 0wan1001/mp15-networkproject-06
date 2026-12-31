using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 대기실과 로비가 같이 쓰는 채팅창. Enter로 입력을 시작하고, 쓴 뒤 Enter로 보낸다.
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

    [Tooltip("귓속말 글자 색. 내가 보낸 것도 같다. 로비에서만 쓴다")]
    [SerializeField] private Color _whisperColor = new(0.8f, 0.6f, 1f);

    [Tooltip("열려 있으면 Enter로 채팅을 시작하지 않는 팝업들")]
    [SerializeField] private GameObject[] _popups;

    private readonly Queue<(Text Text, ChatLine Line)> _lines = new();
    private int _submitFrame;
    private bool _wasPopupOpen;

    /// <summary>지금 글을 보낼 수 있으면 true</summary>
    protected abstract bool CanSend { get; }

    /// <summary>채팅 입력칸</summary>
    protected InputField Input => _input;

    protected virtual void Awake()
    {
        _input.characterLimit = RoomChat.MaxLength;
        _input.onSubmit.AddListener(Submit);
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
        if (TrySend(text)) _input.text = string.Empty;
        ContinueInput();
    }

    /// <summary>입력칸을 열고 커서를 글 끝에 둔다.</summary>
    protected void ContinueInput() => StartCoroutine(ContinueInputRoutine());

    // 입력칸은 열릴 때 글을 전부 선택한다. 남겨 둔 글이 다음 글자에 지워지지 않게 커서를 끝으로 옮긴다.
    private IEnumerator ContinueInputRoutine()
    {
        _input.ActivateInputField();
        // 입력칸은 LateUpdate에서 열린다.
        yield return new WaitForEndOfFrame();
        _input.MoveTextEnd(false);
    }

    /// <summary>글을 보낸다. 거절되면 false다.</summary>
    protected abstract bool TrySend(string text);

    /// <summary>골라 둔 버튼을 그대로 둬야 하면 true. Enter로 확인 버튼을 누르는 팝업이 있는 화면에서 쓴다.</summary>
    protected virtual bool KeepsSelection() => false;

    /// <summary>지금 보여 줄 줄이면 true. 탭이 있는 채팅창에서 쓴다.</summary>
    protected virtual bool IsVisible(ChatLine line) => true;

    /// <summary>보여 줄 줄을 다시 고르고 맨 아래로 간다. 탭을 바꿨을 때 부른다.</summary>
    protected void RefreshLines()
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
}
