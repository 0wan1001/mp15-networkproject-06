# 내 프로필과 유저 프로필

## 목적
로비에서 내 닉네임, 대표 캐릭터, 한 줄 소개를 바꾸고 전적을 본다. 대기실에서는 닉네임을 눌러 그 사람의 프로필과 전적을 본다.
화면은 [화면 스케치](../Design/13-화면-스케치.md) 2-3번과 2-5번, 저장 항목은 [계정·전적 명세](../Design/11-계정-전적-명세.md) 5번을 따른다.

## 구성
| 파일 (`Assets/Scripts/`) | 하는 일 |
|---|---|
| `Network/PlayerProfile` | 프로필 읽기와 저장 |
| `Network/PlayerRecord` | 전적 읽기(`LoadAsync`), 승률 계산(`PlayerRecordData.WinRate`) |
| `Network/PlayerAccount` | 닉네임 규칙 확인, 계정의 닉네임 바꾸기 |
| `UI/LobbyProfileUI` | 로비 왼쪽 위 프로필 칸과 로비에 서 있는 내 캐릭터. `Lobby` 씬의 `UI_Lobby_BtnProfile` |
| `UI/MyProfilePopup` | 내 프로필 팝업. `Prefabs/UI/MyProfilePopup` |
| `UI/UserProfilePopup` | 유저 프로필 팝업. [친구 요청, 친구 삭제, 차단](friends.md)도 하고, 로비에서는 [귓속말](whisper.md)도 시작한다. `Prefabs/UI/UserProfilePopup`, `Room` 씬의 `UI_Room_PopupUserProfile` |
| `UI/RoomSlotUI` | 대기실 카드의 닉네임 버튼. 누르면 유저 프로필 팝업을 연다 |
| `Room/RoomCharacterStage` | 3D 캐릭터를 세우는 무대. 대기실 것을 한 자리로 줄여서 쓴다 |

로비 캐릭터와 팝업의 큰 그림은 같은 그림(`Art/UI/UI_Lobby_Character.renderTexture`)을 보여 준다.

## 저장 모양
`users/{계정 ID}/profile`

| 이름 | 내용 |
|---|---|
| `nickname` | 닉네임. 다른 유저가 읽을 수 있게 계정의 닉네임을 똑같이 적어 둔 것 |
| `character` | 대표 캐릭터 번호 (`CharacterType`, 1~4). 없으면 블레이즈 |
| `intro` | 한 줄 소개. 없으면 빈칸 |

데이터베이스 규칙에서 `profile`은 로그인한 사람이면 읽을 수 있고, 쓰기는 자기 것만 되어야 한다. Firebase 콘솔에서 관리한다. 규칙이 없으면 읽기와 저장이 모두 `Permission denied`로 실패한다.

## 쓰는 방법
```csharp
PlayerProfileData? profile = await PlayerProfile.LoadAsync(userId); // 다른 유저도 읽을 수 있다. 실패하면 null
PlayerRecordData? record = await PlayerRecord.LoadAsync(userId);    // 한 판도 안 했으면 모두 0. 실패하면 null
_userProfilePopup.Open(slot);                                       // 대기실 칸(RoomSlot)의 닉네임과 계정 ID로 연다
```

## 지킬 것
- 내 닉네임은 계정(`PlayerAccount.Nickname`)이 기준이다. `nickname`이 계정과 다르면 로비에 들어올 때 계정에 맞춰 고친다.
- 프로필을 못 불러왔으면 저장을 잠근다. 기본값으로 원래 값을 덮어쓰지 않기 위해서다.
- 저장은 계정 닉네임, 프로필 순서로 한다. 닉네임에서 실패하면 아무것도 바뀌지 않는다. 프로필만 실패하면 "저장 실패"가 떠도 닉네임은 바뀌어 있다. 다시 저장하면 된다.
- 로비의 전적은 끊긴 판의 패배를 더한 뒤에 읽는다.
- 유저 프로필의 닉네임은 프로필이 아니라 대기실 칸의 값을 보여 준다. 계정 ID가 빈 글자면 로그인하지 않은 사람이라 읽지 않고 안내만 띄운다.
- 유저 프로필은 보던 사람이 나가도 닫히지 않는다. 불러오는 중에 다른 사람을 열면 앞사람의 값은 버린다.
- 대표 캐릭터는 게임에서 쓰는 캐릭터와 관계없다. 게임 캐릭터는 대기실에서 고른다.

## 아직 없는 것
- 유저 프로필의 온라인 표시
