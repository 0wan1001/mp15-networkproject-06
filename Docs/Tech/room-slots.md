# 플레이어 슬롯 동기화

## 목적
대기실 4칸(닉네임, 계정 ID, 캐릭터, 팀, 색, 준비)을 모두에게 똑같이 보여 준다.
규칙은 [방 접속 명세](../Design/10-방-접속-명세.md) 3번을 따른다.

## 구성
| 파일 (`Assets/Scripts/`) | 하는 일 |
|---|---|
| `Network/RoomSlot` | 한 칸의 값과 캐릭터 종류(`CharacterType`) |
| `Network/RoomSlots` | 4칸 목록. 호스트만 채우고 비운다. `PlayerNumbers` 프리팹에 붙는다 |
| `Network/PaintColorData` | 페인트 색 10개. 에셋은 `Assets/Data/PaintColors` |
| `UI/RoomSlotUI` | `Room` 씬의 한 칸. 칸마다 하나씩 붙는다. 캐릭터가 바뀌면 무대에 알린다 |
| `UI/RoomSlotLayout` | 카드 4장의 순서와 크기. `UI_Room_Slots`에 붙는다. 자리(개인전 `UI_Room_Place1~4`, 팀전 `UI_Room_TeamPlace1~4`)의 위치와 크기를 카드에 쓴다 |
| `UI/RoomTeamUI` | 팀 줄과 [이 팀으로 옮기기] 버튼(`UI_Room_Teams`). 팀전에서만 보인다 |
| `UI/RoomColorUI` | 페인트 색 10개 버튼(`UI_Room_Colors`). 쓰는 색은 체크, 남이 쓰는 색은 X |
| `UI/RoomCharacterInfoUI` | 내가 고른 캐릭터의 능력치와 스킬(`UI_Room_CharacterInfo`). 내 화면에만 보인다 |
| `Room/CharacterInfoData` | 능력치 칸 수(1~5), 스킬 그림, 이름, 설명. 에셋은 `Assets/Data/CharacterInfo`. 화면에만 쓰고 실제 수치는 `Assets/Data/Characters/`에 있다. 기획서 `06`이 바뀌면 둘 다 고친다 |
| `UI/RoomReadyUI` | `Room` 씬의 준비 / 시작 버튼과 안내 글자(`UI_Room_Ready`). 참가자는 준비, 방장은 시작 |
| `Room/RoomCharacterStage` | 카드에 보일 3D 캐릭터를 세우는 무대. 화면 밖(`Room` 씬의 `CharacterStage`)에 있고, 전용 카메라가 네 자리를 `UI_Room_Characters` 한 장에 찍는다. 카드는 그중 자기 자리만 보여 준다 |

## 흐름
- **들어옴:** 각 PC가 닉네임과 계정 ID를 호스트에게 보냄 → 호스트가 팀과 색을 정해 칸을 채움 → 모두에게 전달
- **카드 순서:** 사람마다 자기 화면에서만 바꾼다. 왼쪽부터 상대 팀 → 빈 칸 → 우리 팀 → 나(맨 오른쪽, 조금 크게). 개인전은 나만 맨 오른쪽이고 나머지는 번호 순서다. 플레이어 번호와 무대의 자리는 그대로다. 순서가 바뀌면 카드가 새 자리로 미끄러진다
- **프로필 보기:** 카드의 닉네임을 누름 → 그 칸의 계정 ID로 [유저 프로필](player-profile.md) 팝업을 연다. 계정 ID는 로그인하지 않았으면 빈 글자다
- **캐릭터 변경:** 내 카드의 화살표 → `RequestCharacter` → 호스트가 준비 전인지 확인하고 바꿈 → 모두에게 전달
- **팀 바꾸기:** [이 팀으로 옮기기] → `RequestTeamChange` → 호스트가 준비 전이고 상대 팀에 자리가 있는지 확인 → 팀과 색을 바꿈 → 모두에게 전달. 색은 옮긴 팀의 색이고, 그 팀에 아무도 없으면 안 쓰는 색을 받는다. 혼자 있던 팀에서 빈 팀으로 가면 쓰던 색을 그대로 쓴다. 내 카드는 제자리에 있고 다른 카드가 움직인다
- **색 바꾸기:** 색 버튼 → `RequestColor(색 번호)` → 호스트가 준비 전이고 남이 안 쓰는 색인지 확인(`IsColorAvailable`) → 색을 바꿈 → 모두에게 전달. 팀전이면 팀원 색도 함께 바뀐다. 팀원이 이미 준비했어도 바뀌고 준비는 그대로다. 두 사람이 동시에 같은 색을 고르면 호스트에 먼저 도착한 요청만 받는다
- **준비:** [준비] → `RequestReady` → 호스트가 캐릭터를 골랐는지 확인하고 바꿈 → 모두에게 전달. 캐릭터는 `Lobby_Ready` 동작을 한다
- **방 설정 변경:** 방장이 저장 → `ChangeSettingsAsync` → 세션에 저장된 뒤에만 칸을 바꿈. 제목만 바뀌면 준비를 유지하고, 맵, 모드, 아이템이 바뀌면 전원 준비를 푼다. 팀전으로 바꾸면 팀을 무작위로 나누고 팀 색은 번호가 빠른 사람의 색이다. 개인전으로 바꾸면 팀을 없애고, 색이 겹치면 번호가 늦은 사람만 안 쓰는 색으로 바꾼다
- **시작:** [시작] → `StartGameAsync` → 입장을 막음 → 조건을 다시 확인 → 모두 게임으로. 그사이 조건이 깨졌으면 입장을 다시 열고 대기실에 남는다
- **나감:** `PlayerNumbers`가 번호를 비움 → 호스트가 같은 번호의 칸을 비움
- **게임에 갔다 옴:** 오브젝트가 씬과 함께 사라지지 않아서 값이 그대로 남는다. 준비만 게임에 들어갔을 때 푼다

## 쓰는 방법
```csharp
RoomSlots.OnChanged += Refresh;                       // 값이 바뀌었을 때. 화면을 켤 때도 한 번 읽는다
RoomSlots slots = RoomSlots.Instance;                 // 접속 전과 나간 뒤에는 null
if (slots != null && slots.TryGetSlot(number, out RoomSlot slot))   // number는 플레이어 번호 1~4
{
    Color32 color = slots.GetColor(slot);
    int team = slot.Team;                             // 1~2, 개인전은 0
    CharacterType character = slot.Character;         // 아직 안 골랐으면 None
}
```

### 시작 조건 (`CanStart`)
- 방장을 포함해 모두 캐릭터를 골랐고, 방장 외 전원이 준비했다.
- 개인전은 2명 이상, 팀전은 팀마다 2명이다.

## 지킬 것
- 닉네임과 계정 ID, 플레이어 번호, 방 정보가 호스트에 모이는 순서는 정해져 있지 않다. 호스트는 닉네임과 계정 ID를 받아 두고, 셋이 다 모이면 칸을 채운다.
- 색은 번호로 보낸다. `PaintColors` 에셋의 색 순서를 바꾸면 처음 받는 색도 바뀐다.

## 아직 없는 것
- 스킬 그림. 지금은 네 캐릭터 모두 번개 아이콘이다. 생기면 `CharacterInfo` 에셋에 넣는다
- 고른 캐릭터로 게임 시작하기. 지금은 모두 블레이즈로 나온다
