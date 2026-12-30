using UnityEngine;
using UnityEngine.UI;

/// <summary>로비 전체 채팅창. 로그인하지 않았으면 입력칸을 막고 이유를 보여 준다.</summary>
[RequireComponent(typeof(LobbyChat))]
public class LobbyChatUI : ChatBoxUI
{
    [Tooltip("입력칸이 비었을 때 보이는 안내 글자")]
    [SerializeField] private Text _placeholder;

    private LobbyChat _chat;

    protected override bool CanSend => _chat.IsConnected;

    protected override void Awake()
    {
        base.Awake();
        _chat = GetComponent<LobbyChat>();
        _chat.OnLineAdded += AddLine;
        if (PlayerAccount.UserId != null) return;

        Input.interactable = false;
        _placeholder.text = "로그인해야 채팅할 수 있어요";
    }

    private void OnDestroy() => _chat.OnLineAdded -= AddLine;

    protected override bool TrySend(string text) => _chat.TrySend(text);

    // 종료 확인창과 되돌리기 확인창은 Enter로도 누를 수 있다.
    protected override bool KeepsSelection() => IsPopupOpen();
}
