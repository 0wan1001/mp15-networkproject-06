# 방 만들기와 입장

## 목적
로비에서 방을 만들거나 방 코드, 방 리스트로 들어가고, 못 들어가면 이유를 알려 준다.
규칙은 [방 접속 명세](../Design/10-방-접속-명세.md)를 따른다.

## 구성
| 파일 (`Assets/Scripts/`) | 하는 일 |
|---|---|
| `Network/PlayerAccount` | 로그인, 회원가입, 내 닉네임 ([로그인과 회원가입](login.md)). 방 접속용 Unity 익명 로그인도 여기 있다 |
| `Network/RoomSettings` | 제목, 맵 번호, 모드, 아이템 여부. 맵 이름 목록도 여기 있다 |
| `Network/RoomService` | 만들기, 입장, 방 리스트 조회, 나가기, 입장 막기, 방 설정 저장, 방 정보, 실패 문구 |
| `UI/LobbyUI`, `CreateRoomPopup`, `JoinRoomPopup` | `Lobby` 씬의 버튼과 팝업 |
| `UI/RoomListRowUI` | 방 리스트의 한 줄. 프리팹은 `Assets/Prefabs/UI/RoomListRow` |
| `Network/NetworkBootstrap` | 접속이 끊기면 `RoomService`에 알린다 |
| `UI/NoticePopup` | 제목, 내용, 확인 버튼만 있는 안내 팝업. 지금은 `Lobby` 씬에서 연결 끊김 안내로 쓴다 |
| `UI/RoomCodeUI` | `Room` 씬의 방 코드 글자와 복사 버튼 |
| `UI/RoomInfoUI` | `Room` 씬 위쪽의 방 제목, 맵, 모드, 아이템 글자. 제목 글자는 `UI_Room_Code` 안에 있다 |
| `UI/RoomSettingsUI` | `Room` 씬의 방 설정 변경 버튼과 팝업(`UI_Room_Settings`). 방장에게만 버튼이 보인다 |
| `UI/RoomLeaveUI` | `Room` 씬의 나가기 버튼과 확인창(`UI_Room_Leave`). 방장에게는 방이 없어진다고 알려 준다 |

## 흐름
- **만들기:** Unity 익명 로그인 → 세션 생성(Relay) → 세션이 호스트를 시작 → 모두 대기실로
- **입장:** Unity 익명 로그인 → 코드나 방 리스트에서 고른 방으로 세션 입장 → 세션이 접속 → 호스트를 따라 대기실로
- **방 리스트:** 방 참가 팝업을 열 때 한 번, 그다음은 [새로 고침]을 누를 때만 조회한다. 고른 방이 사라졌으면 안내하고 다시 조회한다
- **방 설정 변경:** 방장이 [저장] → `RoomSlots.ChangeSettingsAsync` → `RoomService.SaveSettingsAsync`가 세션 정보에 저장 → 모두 `OnRoomChanged`로 새 값을 읽음. 준비 해제와 팀 나누기는 [슬롯 문서](room-slots.md)
- **나가기:** 게임 중이면 먼저 패배를 저장한다 ([전적 저장](player-record.md)). 방장은 세션 삭제, 참가자는 세션 떠나기 → 세션이 접속을 끊음 → 로비로
- **끊김:** 방장이 나감, 강제 종료, 인터넷 끊김 → 각자 끊긴 것을 확인하고 방을 정리 → 로비로 → 안내 팝업. 방장이 직접 나갔으면 "방 종료 안내", 나머지는 "연결 끊김 안내"가 뜬다. 직접 나간 사람에게는 안내가 뜨지 않는다

## 쓰는 방법
```csharp
// 버튼
await RoomService.LeaveAsync();                  // 대기실에서 나가기. 로비 이동까지 한다. 방장이면 방이 없어진다
await RoomService.LeaveMatchAsync();             // 게임 중에 나가기. 패배를 저장한 뒤 LeaveAsync를 한다
if (await RoomService.CloseEntryAsync())         // 게임 시작 (방장만). "게임 중"으로 바꾸고 입장을 막는다
    SceneFlow.LoadForEveryone(SceneFlow.Game);
SceneFlow.LoadForEveryone(SceneFlow.Room);       // 대기실 복귀 (방장만)
await RoomService.OpenEntryAsync();              // "대기 중"으로 바꾸고 입장을 다시 연다

// 방 정보 (방장과 참가자 모두 같은 값을 읽는다)
if (RoomService.IsInRoom)
{
    string code = RoomService.Code;
    RoomSettings settings = RoomService.Settings;             // Title, MapNumber, Mode, HasItems
    string mapName = RoomSettings.GetMapName(settings.MapNumber);
    bool isInGame = RoomService.IsInGame;
}
RoomService.OnRoomChanged += Refresh;            // 방 정보가 생기거나 바뀌었을 때
bool isLocked = RoomService.IsBusy;              // 처리 중. 버튼을 잠근다
string nickname = PlayerAccount.Nickname;        // 내 닉네임
```

## 지킬 것
- 로비에 들어오면 `RoomService.PrepareAsync()`가 미리 로그인한다. 방 만들기와 입장을 처음 누를 때 약 0.5초가 줄어든다.
- Relay 지역은 도쿄(`asia-northeast1`)로 고정했다. 외국에서 하는 사람이 있으면 `RoomService`의 `RelayRegion`을 다시 정한다.
- `StartHost`, `StartClient`, `Shutdown`을 직접 부르지 않는다. 세션이 한다.
- 참가자는 대기실 화면이 먼저 열리고 약 0.4초 뒤에 방 정보가 온다. 화면을 켤 때 `IsInRoom`을 확인하고 `OnRoomChanged`도 구독한다.
- `CloseEntryAsync`, `OpenEntryAsync`, `SaveSettingsAsync`가 false를 주면 서버에 저장되지 않은 것이다. 다시 부르지 않으면 방 상태가 그대로 남는다.
- 접속이 끊긴 사람을 로비로 보내는 일은 `RoomService`가 한다. 화면마다 따로 만들지 않는다.
- 방장이 강제 종료되거나 인터넷이 끊기면 나머지는 약 10초 뒤에 안다. `NetworkManager` 프리팹의 `Disconnect Timeout MS` 값이다. 방장이 직접 나가면 바로 안다.
- 인터넷이 끊긴 채 나가면 그 방이 서비스에 남아 새 방에 못 들어간다. 그래서 만들기와 입장 전에 남은 방부터 정리한다.
- Play는 `Title` 씬에서 시작한다. `NetworkManager`가 거기에만 있다.

## 방 리스트 조회
Multiplayer Services 2.6.0에서 직접 확인한 것이다.
- 꽉 찬 방과 게임 중인 방도 조회에 나온다. 게임 중인 방은 못 누르게 보여 주고, 대기 중인데 꽉 찬 방은 `RoomService.GetRoomsAsync()`가 뺀다.
- 쉬지 않고 연달아 조회하면 `request_rate_limited`로 거절된다. 그래서 `JoinRoomPopup`이 조회 사이에 2초를 둔다.

## 입장 실패를 구분하는 방법
Multiplayer Services 2.6.0에서 실제로 받은 값이다. 꽉 참과 게임 중은 오류 번호가 없고 문장만 다르다.
**패키지를 올리면 문장이 그대로인지 다시 확인한다.** 달라지면 모두 "서버에 연결하지 못했습니다"로 나온다.

| 상황 | `SessionException.Error` | `Message` |
|---|---|---|
| 꽉 참 (5번째 입장) | `Unknown` | `session is full` |
| 게임 중 (잠김). 꽉 찼어도 이쪽이 먼저 | `Unknown` | `session is locked` |
| 없는 코드, 방장이 나간 방 | `SessionNotFound` | `session not found` |
| 코드에 쓰지 않는 글자 (`Z`, `1` 등) | `Unknown` | `... contains an invalid character ...` |
| 한글 등 | `Unknown` | `request failed validation ...` |
| 연결 실패 | `Unknown` | `(0) Cannot connect to destination host` |
| 연결 실패 (로그인 전) | `SessionException`이 아님 | `RequestFailedException`이 온다 |

## 아직 없는 것
- 슬롯과 준비, 금지어
- 인터넷이 끊긴 채 방장이 나가면 방이 서버에 남고, 그 코드로 들어가면 "서버에 연결하지 못했습니다"가 나온다
- 빌드한 게임을 한 PC에서 두 개 켜면 방 접속용 Unity 계정이 같아진다. 이 계정은 Play Mode 가상 플레이어끼리만 나뉜다
