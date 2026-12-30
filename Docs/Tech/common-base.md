# 공통 뼈대

## 목적
씬 4개, 접속, 플레이어 번호, 씬 이동을 한곳에 모아 둔다. 각자 기능은 이 위에 만든다.

## 구성
| 파일 (`Assets/`) | 하는 일 |
|---|---|
| `Scenes/Title`, `Lobby`, `Room`, `Game` | 화면 4개. 각자 맡은 화면을 채운다. 결과창은 `Game` 안의 UI로 만든다 |
| `Prefabs/Network/NetworkManager` | `Title`에 하나만 둔다. 씬이 바뀌어도 남는다 |
| `Scripts/Network/NetworkBootstrap` | NetworkManager가 두 개 생기는 것을 막고, 서버가 시작되면 `PlayerNumbers`를 만든다 |
| `Prefabs/Network/PlayerNumbers`, `Scripts/Network/PlayerNumbers` | 플레이어 번호(1~4) 배정과 조회. 씬에 직접 놓지 않는다 |
| `Scripts/Network/SceneFlow` | 씬 이름과 씬 이동 |
| `Scripts/Game/Map/MapLoader` | 방에서 고른 맵을 각자 PC에 띄우고, 캐릭터가 생길 때까지 카메라로 내 시작 위치를 비춘다. `Game` 씬에 있다 |
| `Scripts/Game/Map/GameMap` | 맵 프리팹의 시작 위치 4곳. 플레이어 번호로 찾는다 |
| `Scripts/Game/GamePlayerSpawner` | 게임 씬에 모두 들어오면 호스트가 그 맵의 시작 위치에 캐릭터를 만든다 |
| `Scripts/Network/DevFlowPanel` | 화면 왼쪽 위의 테스트용 임시 버튼 |

## 테스트하는 방법
1. `Title` 씬에서 Play → **로비로**
2. 한 명은 **방 만들기**, 나머지는 **방 참가**에서 방 코드 입력 (인터넷 필요. [방 만들기와 코드 입장](room-session.md))
3. 방장이 **게임 시작** 또는 **대기실로**. 게임 중에는 새로 들어올 수 없다

## 쓰는 방법
```csharp
int myNumber = PlayerNumbers.Instance.LocalNumber;            // 내 번호. 없으면 0
int number = PlayerNumbers.Instance.GetNumber(OwnerClientId); // 접속 ID → 번호
PlayerNumbers.Instance.TryGetClientId(2, out ulong clientId); // 번호 → 접속 ID

SceneFlow.LoadLocal(SceneFlow.Lobby);       // 내 PC만 이동 (타이틀, 로비)
SceneFlow.LoadForEveryone(SceneFlow.Game);  // 방 전체 이동 (호스트만)
```

## 지킬 것
- 번호는 호스트가 비어 있는 가장 작은 번호로 준다. 나가면 비고, 다른 사람 번호는 안 바뀐다. 직접 계산하지 않는다.
- `PlayerNumbers.Instance`는 접속 중에만 있다. 접속 전에 켜지는 화면에서는 null인지 먼저 확인한다. 접속 직후에는 `LocalNumber`가 잠깐 0일 수 있으므로 `OnNumberAssigned`를 함께 쓴다.
- `OnNumberAssigned`, `OnNumberReleased`는 구독한 뒤의 변화만 알려 준다. 이미 있는 번호는 `GetNumber`로 읽는다.
- NetworkManager의 Player Prefab은 비워 둔다. 넣으면 게임 씬이 아닌 곳에서 캐릭터가 생겨 오류가 난다.
- `Player.prefab`의 `CharacterController`는 꺼 둔다. 켜 두면 참가한 사람이 시작 위치가 아니라 가운데에서 나온다. 내 캐릭터는 `PlayerMovement`가 켠다.
- 바닥과 햇빛은 맵 프리팹에 들어 있다. `Game` 씬에 따로 넣지 않는다. `Game` 씬만 따로 열고 Play하면 맵이 뜨지 않는다.
- 새 맵은 프리팹 맨 위에 `GameMap`을 붙이고, `MapLoader`의 목록에 맵 번호 순서대로 넣는다.
- 대기실 슬롯(닉네임, 캐릭터, 팀, 색, 준비)은 번호를 받아서 따로 관리한다.

## 나중에 바꿀 것
- 게임 시작 처리: 지금은 플레이어 번호 순서대로 시작 위치에 선다. 개인전 랜덤과 팀전 양쪽 배치는 없다. 로딩 기다리기와 카운트다운은 `match-timer.md`에 있다.
- 타이틀, 대기실, 게임 화면에 진짜 버튼이 생기면 `DevFlowPanel`을 지운다.
