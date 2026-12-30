using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>대기실 채팅창. Enter로 입력을 시작하고, 쓴 뒤 Enter로 보낸다. 채팅 내용은 RoomChat이 갖고 있다.</summary>
public class RoomChatUI : MonoBehaviour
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

    [Tooltip("입장, 퇴장 알림 글자 색")]
    [SerializeField] private Color _noticeColor = Color.gray;

    [Tooltip("열려 있으면 Enter로 채팅을 시작하지 않는 팝업들")]
    [SerializeField] private GameObject[] _popups;

    private readonly Queue<Text> _lineTexts = new();
    private int _submitFrame;

    private void Awake()
    {
        _input.characterLimit = RoomChat.MaxLength;
        _input.onSubmit.AddListener(Submit);
    }

    private void OnEnable()
    {
        RoomChat.OnLineAdded += AddLine;
        // 게임에 갔다 왔으면 전에 한 채팅이 남아 있다. 참가자는 대기실이 먼저 열리면 아직 없을 수 있다.
        if (RoomChat.Instance == null) return;
        foreach (ChatLine line in RoomChat.Instance.Lines) AddLine(line);
    }

    private void OnDisable() => RoomChat.OnLineAdded -= AddLine;

    private void Update()
    {
        // 누른 버튼이 선택된 채로 남으면 Enter가 그 버튼을 또 누른다.
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected != null && selected.TryGetComponent(out Button _)) EventSystem.current.SetSelectedGameObject(null);

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || _input.isFocused || _submitFrame == Time.frameCount || IsPopupOpen()) return;
        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) _input.ActivateInputField();
    }

    // 빈칸에서 Enter를 누르면 입력을 끝낸다.
    private void Submit(string text)
    {
        _submitFrame = Time.frameCount;
        if (string.IsNullOrWhiteSpace(text) || RoomChat.Instance == null)
        {
            // 선택된 채로 두면 같은 Enter가 입력칸을 다시 연다.
            EventSystem.current.SetSelectedGameObject(null);
            return;
        }

        // 너무 빨리 보내서 거절되면 쓴 글을 남겨 둔다.
        if (RoomChat.Instance.TrySend(text)) _input.text = string.Empty;
        StartCoroutine(ContinueInputRoutine());
    }

    // 입력칸은 열릴 때 글을 전부 선택한다. 남겨 둔 글이 다음 글자에 지워지지 않게 커서를 끝으로 옮긴다.
    private IEnumerator ContinueInputRoutine()
    {
        _input.ActivateInputField();
        // 입력칸은 LateUpdate에서 열린다.
        yield return new WaitForEndOfFrame();
        _input.MoveTextEnd(false);
    }

    private void AddLine(ChatLine line)
    {
        // 지난 채팅을 올려 보는 중이면 맨 아래로 끌고 가지 않는다.
        bool isAtBottom = _scroll.content.rect.height <= _scroll.viewport.rect.height
            || _scroll.verticalNormalizedPosition <= BottomThreshold;

        // 새 줄은 맨 아래에 들어가서 나머지를 위로 민다. 얼마나 밀렸는지 바로 앞줄로 잰다.
        int lineCount = _scroll.content.childCount;
        Transform previousLine = lineCount > 0 ? _scroll.content.GetChild(lineCount - 1) : null;
        float previousY = previousLine != null ? previousLine.localPosition.y : 0f;

        Text lineText = _lineTexts.Count < RoomChat.MaxLines
            ? Instantiate(_linePrefab, _scroll.content)
            : _lineTexts.Dequeue();
        lineText.transform.SetAsLastSibling();
        lineText.text = line.Text;
        lineText.color = line.IsNotice ? _noticeColor : line.IsMine ? _myColor : _chatColor;
        lineText.gameObject.SetActive(true);
        _lineTexts.Enqueue(lineText);

        LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.content);
        if (isAtBottom)
        {
            _scroll.verticalNormalizedPosition = 0f;
            return;
        }
        _scroll.content.anchoredPosition += Vector2.down * (previousLine.localPosition.y - previousY);
    }

    private bool IsPopupOpen()
    {
        foreach (GameObject popup in _popups)
        {
            if (popup.activeSelf) return true;
        }
        return false;
    }
}
