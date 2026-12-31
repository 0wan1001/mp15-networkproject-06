# 대기실 채팅

## 목적
방 안 사람끼리 글을 주고받고, 누가 들어오고 나갔는지 알려 준다.
규칙은 [대기 구조](../Design/05-대기-구조.md) 9번을 따른다.

## 구성
| 파일 (`Assets/Scripts/`) | 하는 일 |
|---|---|
| `Network/RoomChat` | 채팅을 받아 확인하고 모두에게 전달한다. 최근 50줄을 갖고 있다. `PlayerNumbers` 프리팹에 붙는다 |
| `UI/RoomChatUI` | `Room` 씬의 채팅창(`UI_Room_Chat`). `RoomChat`과 채팅창을 잇는다 |
| `Network/WhisperChat` | [귓속말](whisper.md). 나에게만 보인다 |
| `UI/ChatBoxUI` | 탭, 입력, 줄 표시, 스크롤. [로비 채팅](lobby-chat.md)과 같이 쓴다 |

## 흐름
- **보내기:** Enter → `TrySend` → 귓속말이 아니면 호스트가 글자 수, 간격, 칸이 있는 사람인지 확인 → 번호와 내용을 모두에게 전달 → 받은 쪽이 슬롯에서 닉네임을 찾아 `[닉네임]: 내용`으로 표시. [차단](friends.md)한 사람의 글은 표시하지 않는다
- **글자 색:** 내 채팅은 노란색, 다른 사람은 흰색, 알림은 흐린 보라색. `RoomChatUI`의 색 칸에서 바꾼다
- **입장, 퇴장 알림:** 따로 보내지 않는다. 각 PC가 `RoomSlots.OnChanged`에서 사람이 바뀐 칸을 찾아 만든다. 내가 들어온 것은 나에게 알리지 않는다
- **게임에 갔다 옴:** 오브젝트가 씬과 함께 사라지지 않아서 채팅이 남는다. 대기실이 열리면 `Lines`를 다시 그린다
- **나중에 들어온 사람:** 들어온 뒤의 채팅만 본다

## 쓰는 방법
```csharp
RoomChat chat = RoomChat.Instance;               // 접속 전과 나간 뒤에는 null
bool isSent = chat.TrySend("안녕", false);        // 비었거나 1초 안에 또 보내면 false. true를 넘기면 귓속말
foreach (ChatLine line in chat.Lines) { }        // line.Text, line.IsNotice, line.IsMine
RoomChat.OnLineAdded += AddLine;                 // 새 줄이 생겼을 때
```

## 지킬 것
- 최대 글자 수, 보관 줄 수, 보내는 간격은 `RoomChat` 위쪽의 상수로 바꾼다.
- 금지어는 `RoomChat.Clean`에서 가린다. 목록 고치는 법은 [금지어](banned-words.md) 문서를 본다.
- 줄 글자는 서식(Rich Text)을 꺼 둔다. 켜면 `<size=100>` 같은 글로 남의 화면을 망칠 수 있다.
- 새 팝업을 만들면 `RoomChatUI`의 `Popups`에 넣는다. 넣지 않으면 팝업이 열려 있을 때 Enter가 뒤쪽 채팅으로 간다.
- `RoomChatUI`는 누른 버튼의 선택을 바로 푼다. 그대로 두면 Enter가 마지막에 누른 버튼을 또 누른다.
