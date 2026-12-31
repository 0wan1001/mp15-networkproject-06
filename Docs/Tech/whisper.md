# 귓속말

## 목적
로비에 있는 한 사람에게만 글을 보낸다. 친구 채팅도 이것을 쓴다.
규칙은 [로비 구조](../Design/04-로비-구조.md) 2번, 화면은 [화면 스케치](../Design/13-화면-스케치.md) 2번을 따른다.

## 구성
| 파일 (`Assets/Scripts/`) | 하는 일 |
|---|---|
| `Network/WhisperService` | Firebase로 귓속말을 보내고 받는다 |
| `Network/LobbyPresence` | 내가 로비에 있다고 `lobbyUsers`에 적어 둔다. [광장](plaza.md)과 같이 쓴다 |
| `Network/LobbyChat` | `/w`를 알아보고 귓속말과 전체 채팅을 나눈다 |
| `UI/LobbyChatUI` | [전체], [귓속말] 탭과 입력칸 왼쪽의 보내는 곳 버튼. `Lobby` 씬의 `UI_Lobby_Chat` |
| `UI/UserProfilePopup` | [귓속말] 버튼. 로비에서만 보인다 |

## 쓰는 방법
- **보내기:** `/w 닉네임#숫자 내용`. 한글 자판 그대로 친 `/ㅈ`도 된다
- **프로필에서:** [귓속말]을 누르면 입력칸에 `/w 닉네임#숫자`가 채워진다
- **[전체] 탭:** 전체 채팅과 귓속말이 모두 보인다
- **[귓속말] 탭:** 귓속말과 알림만 보인다
- **보내는 곳 버튼:** 입력칸 왼쪽에 있다. 누를 때마다 [전체] ↔ [귓속말]로 바뀐다. 탭을 누르면 그 탭에 맞춰 바뀐다. 탭은 보는 것만 고르므로 [전체] 탭을 보면서 귓속말을 이어 쓸 수 있다. `/w`로 시작하는 글은 버튼과 상관없이 귓속말이다
- **받을 사람:** 보내는 곳이 [귓속말]일 때 이름 없이 쓰면 마지막으로 보낸 사람에게 간다. 아직 보낸 적이 없으면 처음 귓속말을 보내 온 사람에게 간다. 받을 사람은 입력칸에 보인다
- **보이는 모양:** 보낸 것은 `[귓속말] 준빈님에게: 내용`, 받은 것은 `[귓속말] 준빈님: 내용`. 색은 둘 다 보라색이다

## 흐름
- **들어옴:** 광장이 `lobbyUsers`에 나를 적고, 채팅이 `whispers/{내 ID}`를 받기 시작한다
- **보내기:** 닉네임#숫자로 계정을 찾고 → 로비에 있는지 광장이 받아 둔 목록에서 보고 → `whispers/{받는 사람 ID}`에 적는다. 없는 사람, 로비에 없는 사람, 나, 내가 차단한 사람, 나를 차단한 사람이면 안내만 띄운다
- **받기:** 받자마자 서버에서 지운다. [차단](friends.md)한 사람의 글은 보여 주지 않는다.
- **나감:** `lobbyUsers`에서 나를 지운다. 게임이 꺼지거나 연결이 끊기면 서버가 지운다

## 저장 위치
| 위치 | 값 |
|---|---|
| `lobbyUsers/{계정 ID}` | 로비에 들어온 시각 (밀리초). 로비에 있는 동안만 있다 |
| `whispers/{받는 사람 ID}/{글 ID}` | `userId`, `nickname`, `number`(#숫자), `text`(1~50자), `time`. 받으면 지워진다 |

## 데이터베이스 규칙
Firebase 콘솔의 Realtime Database → 규칙에서, `users`와 같은 높이에 아래를 **추가**한다. [친구 규칙](friends.md)이 먼저 있어야 한다. 한 번에 같이 넣어도 된다. 없으면 로비 채팅창에 「귓속말에 연결하지 못했어요」가 뜬다. 전체 채팅은 그대로 된다.

```json
"lobbyUsers": {
  ".read": "auth != null",
  "$uid": {
    ".write": "auth != null && auth.uid === $uid",
    ".validate": "newData.val() === now"
  }
},
"whispers": {
  "$to": {
    ".read": "auth != null && auth.uid === $to",
    "$id": {
      ".write": "auth != null && ((!data.exists() && $to !== auth.uid && root.child('lobbyUsers').child($to).exists()) || (auth.uid === $to && !newData.exists()))",
      ".validate": "newData.hasChildren(['userId', 'nickname', 'number', 'text', 'time'])",
      "userId": { ".validate": "newData.val() === auth.uid" },
      "nickname": { ".validate": "newData.isString() && newData.val().length >= 1 && newData.val().length <= 8" },
      "number": { ".validate": "newData.val() === root.child('userNumbers').child(auth.uid).val()" },
      "text": { ".validate": "newData.isString() && newData.val().length >= 1 && newData.val().length <= 50" },
      "time": { ".validate": "newData.val() === now" },
      "$other": { ".validate": false }
    }
  }
}
```
받는 사람만 읽고 지울 수 있다. 로비에 없는 사람에게는 쓸 수 없다.

## 지킬 것
- 글자 수를 바꾸면 `RoomChat.MaxLength`와 위 규칙의 50을 같이 바꾼다. `/w 닉네임#숫자`는 글자 수에 넣지 않는다.
- 로그아웃을 만들 때는 로그아웃하기 전에 로비를 떠난 것으로 적어야 한다. 로그아웃한 뒤에는 `lobbyUsers`를 지울 수 없다.

## 아직 없는 것
- 대기실이나 게임에 있는 사람과의 귓속말
- 지난 귓속말 보기. 로비를 나갔다 오면 사라진다
- 귓속말만 따로 남기기. 전체 채팅과 합쳐서 50줄까지만 남는다
- 방향키로 탭 바꾸기
