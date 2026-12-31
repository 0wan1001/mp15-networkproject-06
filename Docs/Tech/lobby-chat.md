# 로비 전체 채팅

## 목적
로비에 있는 사람끼리 글을 주고받는다.
규칙은 [로비 구조](../Design/04-로비-구조.md) 2번을 따른다. 한 사람에게만 보내는 글은 [귓속말](whisper.md), 금지어는 [금지어](banned-words.md) 문서를 본다.

## 구성
| 파일 (`Assets/Scripts/`) | 하는 일 |
|---|---|
| `Network/LobbyChat` | Firebase Realtime Database에 글을 올리고, 새 글을 받는다 |
| `UI/LobbyChatUI` | `Lobby` 씬의 채팅창(`UI_Lobby_Chat`). 로그인하지 않았으면 입력칸을 막는다 |
| `UI/ChatBoxUI` | 입력, 줄 표시, 스크롤. [대기실 채팅](room-chat.md)과 같이 쓴다 |

## 흐름
로비에서는 방에 접속하지 않아서 Netcode를 쓸 수 없다. 그래서 로그인과 전적에 쓰는 Firebase를 쓴다.

- **들어옴:** 최근 글 20줄을 받고, 그 뒤로 새 글을 바로 받는다. 둘 중 한 명이라도 [차단](friends.md)했으면 서로의 글을 보여 주지 않는다
- **보내기:** Enter → `TrySend` → `lobbyChat`에 저장 → 로비에 있는 모두가 받는다. 내 글도 이 길로 나에게 온다
- **실패:** 채팅창에 「채팅에 연결하지 못했어요」나 「방금 쓴 글을 보내지 못했어요」가 뜬다. 연결에 실패하면 로비에 다시 들어와야 다시 연결한다
- **나감:** 방이나 타이틀로 가면 받기를 멈춘다

## 저장 위치
`lobbyChat/{글 ID}`

| 이름 | 뜻 |
|---|---|
| `userId` | 보낸 사람의 계정 ID |
| `nickname` | 보낼 때의 닉네임 |
| `text` | 내용 (1~50자) |
| `time` | 서버가 받은 시각 (밀리초) |

글은 저절로 지워지지 않는다. 많이 쌓이면 Firebase 콘솔에서 `lobbyChat`을 지운다.

## 데이터베이스 규칙
Firebase 콘솔의 Realtime Database → 규칙에서, `users`와 같은 높이에 아래를 **추가**한다. 원래 있던 규칙은 지우지 않는다. 없으면 `Permission denied`로 실패한다.

```json
"lobbyChat": {
  ".read": "auth != null",
  "$id": {
    ".write": "auth != null && !data.exists()",
    ".validate": "newData.hasChildren(['userId', 'nickname', 'text', 'time'])",
    "userId": { ".validate": "newData.val() === auth.uid" },
    "nickname": { ".validate": "newData.isString() && newData.val().length >= 1 && newData.val().length <= 8" },
    "text": { ".validate": "newData.isString() && newData.val().length >= 1 && newData.val().length <= 50" },
    "time": { ".validate": "newData.val() === now" },
    "$other": { ".validate": false }
  }
}
```
로그인한 사람만 읽고 쓴다. 자기 계정 ID로만 쓸 수 있고, 올린 글은 고치거나 지울 수 없다.

## 지킬 것
- 글자 수와 보내는 간격은 `RoomChat`의 상수를 같이 쓴다. 글자 수를 바꾸면 위 규칙의 50도 바꾼다.
- 로비에 팝업을 새로 만들면 `UI_Lobby_Chat`의 `Popups`에도 넣는다.
- 채팅을 쓰다가 누른 ESC는 입력만 끝낸다. 환경 설정은 한 번 더 눌러야 열린다.

## 아직 없는 것
- 보내는 간격(1초)은 게임에서만 막는다. 데이터베이스 규칙으로는 막지 않는다
