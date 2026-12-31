using UnityEngine;

/// <summary>로비 채팅창. 로그인하지 않았으면 입력칸을 막고 이유를 보여 준다.</summary>
[RequireComponent(typeof(LobbyChat))]
public class LobbyChatUI : ChatBoxUI
{
    private LobbyChat _chat;

    protected override bool CanSend => _chat.IsConnected;

    protected override string WhisperTarget => _chat.Whisper.Target;

    protected override void Awake()
    {
        _chat = GetComponent<LobbyChat>();
        _chat.OnLineAdded += AddLine;
        _chat.Whisper.OnTargetChanged += ShowPlaceholder;
        base.Awake();
        if (PlayerAccount.UserId == null) Lock("로그인해야 채팅할 수 있어요");
    }

    private void OnDestroy()
    {
        _chat.OnLineAdded -= AddLine;
        _chat.Whisper.OnTargetChanged -= ShowPlaceholder;
    }

    protected override bool TrySend(string text, bool isWhisperMode) => _chat.TrySend(text, isWhisperMode);

    // 종료 확인창과 되돌리기 확인창은 Enter로도 누를 수 있다.
    protected override bool KeepsSelection() => IsPopupOpen();
}
