# 친구 목록과 차단

## 목적
`닉네임#숫자`로 친구를 찾아 요청하고, 받은 요청을 수락하거나 거절한다. 싫은 사람은 차단한다.
화면은 [화면 스케치](../Design/13-화면-스케치.md) 2-3번을 따른다.

## 구성
| 파일 (`Assets/Scripts/`) | 하는 일 |
|---|---|
| `Network/FriendService` | 친구, 받은 요청, 차단 목록과 `#숫자`. Firebase에서 읽고 쓴다 |
| `UI/FriendsPopup` | 로비 오른쪽에 열리는 친구 목록. `Prefabs/UI/FriendsPopup`, `Lobby` 씬의 `UI_Lobby_PopupFriends` |
| `UI/FriendRowUI` | 목록의 한 줄. `Prefabs/UI/FriendRow` |
| `UI/ConfirmPopup` | 삭제와 차단을 한 번 더 묻는 팝업. `Prefabs/UI/ConfirmPopup` |
| `UI/UserProfilePopup` | [유저 프로필](player-profile.md)에도 친구 요청, 친구 삭제, 차단 버튼이 있다 |

## 흐름
- **연결:** 로비에 들어오면 `ConnectAsync`가 네 목록(친구, 받은 요청, 내가 차단한 사람, 나를 차단한 사람)을 받기 시작한다. 방과 게임에 가도 계속 받는다. 실패하면 로비에 다시 들어오거나 친구 목록을 열 때 다시 해 본다
- **`#숫자`:** 숫자가 없는 계정은 이때 0000~9999 중 안 쓰는 것을 하나 받는다. 닉네임을 바꿔도 그대로다
- **요청:** 숫자로 계정을 찾고 닉네임도 맞는지 본다. 상대가 먼저 요청했으면 바로 친구가 된다
- **삭제:** 두 사람의 목록에서 모두 빠진다. 상대에게 알리지 않는다
- **차단:** 친구와 주고받은 요청을 지운다. 그 뒤로 로비 채팅과 [광장](plaza.md)에서는 서로 보이지 않는다. 대기실 채팅과 친구 요청은 차단한 쪽에서만 숨긴다. 차단당한 사람이 귓속말을 보내면 보낼 수 없다고 안내한다. 같은 방에는 들어올 수 있다

## 저장 위치
| 위치 | 값 |
|---|---|
| `userNumbers/{계정 ID}` | 그 계정의 숫자 네 자리 (글자) |
| `numberOwners/{숫자}` | 그 숫자를 쓰는 계정 ID. 숫자로 사람을 찾을 때 쓴다 |
| `friends/{계정 ID}/{친구 ID}` | 친구가 된 시각 (밀리초). 두 사람 쪽에 모두 적는다 |
| `friendRequests/{받는 사람 ID}/{보낸 사람 ID}` | 요청한 시각 (밀리초) |
| `blocks/{계정 ID}/{차단한 사람 ID}` | 차단한 시각 (밀리초) |
| `blockedBy/{계정 ID}/{나를 차단한 사람 ID}` | 차단한 시각 (밀리초). `blocks`와 같이 적고 같이 지운다 |

## 데이터베이스 규칙
Firebase 콘솔의 Realtime Database → 규칙에서, `users`와 같은 높이에 아래를 **추가**한다. 원래 있던 규칙은 지우지 않는다. 없으면 `Permission denied`로 실패한다.

```json
"userNumbers": {
  "$uid": {
    ".read": "auth != null",
    ".write": "auth != null && auth.uid === $uid && !data.exists()",
    ".validate": "newData.isString() && newData.parent().parent().child('numberOwners').child(newData.val()).val() === auth.uid"
  }
},
"numberOwners": {
  "$number": {
    ".read": "auth != null",
    ".write": "auth != null && !data.exists()",
    ".validate": "$number.matches(/^[0-9][0-9][0-9][0-9]$/) && newData.val() === auth.uid && newData.parent().parent().child('userNumbers').child(auth.uid).val() === $number"
  }
},
"friends": {
  "$uid": {
    ".read": "auth != null && auth.uid === $uid",
    "$friend": {
      ".write": "auth != null && ((!newData.exists() && (auth.uid === $uid || auth.uid === $friend)) || (auth.uid === $uid && root.child('friendRequests').child($uid).child($friend).exists()) || (auth.uid === $friend && root.child('friendRequests').child($friend).child($uid).exists()))",
      ".validate": "newData.val() === now"
    }
  }
},
"friendRequests": {
  "$to": {
    ".read": "auth != null && auth.uid === $to",
    "$from": {
      ".write": "auth != null && ((auth.uid === $from && $to !== $from) || (auth.uid === $to && !newData.exists()))",
      ".validate": "newData.val() === now"
    }
  }
},
"blocks": {
  "$uid": {
    ".read": "auth != null && auth.uid === $uid",
    "$blocked": {
      ".write": "auth != null && auth.uid === $uid",
      ".validate": "newData.val() === now"
    }
  }
},
"blockedBy": {
  "$uid": {
    ".read": "auth != null && auth.uid === $uid",
    "$blocker": {
      ".write": "auth != null && auth.uid === $blocker",
      ".validate": "newData.val() === now"
    }
  }
}
```
- 한 계정은 숫자를 하나만 가질 수 있고, 바꾸거나 지울 수 없다.
- 친구는 요청을 받은 사람만 맺을 수 있다. 삭제는 둘 다 할 수 있다.
- 친구, 받은 요청, 차단 목록은 본인만 읽을 수 있다. `blockedBy`는 차단당한 사람이 읽고 차단한 사람이 쓴다.
- `blockedBy`가 생기기 전에 한 차단은 상대 화면에서 숨겨지지 않는다. 풀고 다시 차단하면 된다.

## 쓰는 방법
```csharp
if (FriendService.IsBlocked(userId)) return;                          // 차단한 사람의 글 숨기기 (대기실)
if (FriendService.IsHiddenInLobby(userId)) return;                    // 한쪽이라도 차단했으면 숨기기 (로비)
FriendResult result = await FriendService.RequestAsync(userId);       // 예외는 나지 않는다
string message = FriendService.GetMessage(result);
_userProfilePopup.Open(userId, nickname);                             // 프로필 열기
```

## 지킬 것
- 사람은 닉네임이 아니라 계정 ID로 구분한다.
- 새 채팅을 만들면 받을 때 `IsBlocked`나 `IsHiddenInLobby`를 확인한다.
- 숫자는 10000개뿐이라 계정도 10000개까지만 숫자를 받을 수 있다.
- 로그아웃하면 `FriendService.Clear`가 목록과 숫자를 비운다. 늦게 끝난 앞 계정의 요청은 `_loginId`로 걸러낸다.

## 아직 없는 것
- 온라인 표시, 방 초대
- 이미 화면에 나온 글은 차단해도 남는다. 로비 글은 로비에 다시 들어오면 사라진다
