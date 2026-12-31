/// <summary>대기실 채팅창. 채팅 내용은 RoomChat이 갖고 있다.</summary>
public class RoomChatUI : ChatBoxUI
{
    protected override bool CanSend => RoomChat.Instance != null;

    protected override string WhisperTarget => RoomChat.Instance != null ? RoomChat.Instance.Whisper.Target : null;

    private void OnEnable()
    {
        RoomChat.OnLineAdded += AddLine;
        RoomChat.OnWhisperTargetChanged += ShowPlaceholder;
        // 게임에 갔다 왔으면 전에 한 채팅이 남아 있다. 참가자는 대기실이 먼저 열리면 아직 없을 수 있다.
        if (RoomChat.Instance == null) return;
        foreach (ChatLine line in RoomChat.Instance.Lines) AddLine(line);
    }

    private void OnDisable()
    {
        RoomChat.OnLineAdded -= AddLine;
        RoomChat.OnWhisperTargetChanged -= ShowPlaceholder;
    }

    protected override bool TrySend(string text, bool isWhisperMode) =>
        RoomChat.Instance.TrySend(text, isWhisperMode);
}
