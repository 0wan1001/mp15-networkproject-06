# 머리 위 닉네임과 피격 게이지

## 목적
모든 캐릭터 머리 위에 닉네임과 피격 게이지를 띄워, 누가 몇 칸 맞았고 기절했는지 보이게 한다.
모양은 [화면 스케치](../Design/13-화면-스케치.md) 4번을 따른다.

## 구성
| 파일 | 하는 일 |
|---|---|
| `Assets/Scripts/Game/Player/PlayerNameTag` | 닉네임을 넣고, 게이지에 이 캐릭터를 연결하고, 늘 화면 쪽을 보게 함. `Player.prefab`에 붙어 있음 |
| `Assets/Scripts/UI/HitGaugeUI` | 칸 그림과 "기절!"을 바꿈. 내 화면 왼쪽 아래 게이지와 같은 스크립트 |
| `Player.prefab`의 `NameTag` | 월드 공간 캔버스. `Nickname`, `Gauge`, `GaugeBack`, `StunText` |

게이지 그림은 `Assets/ThirdParty/PaintUI`에서 가져온다.

## 흐름
캐릭터가 생길 때 각 PC가 `RoomSlots`에서 닉네임을 읽어 한 번 넣는다. 칸 수와 기절은 `PlayerHitState`에서 매 프레임 읽는다. 네트워크로 새로 보내는 값은 없다.

## 지킬 것
- 내 닉네임은 노란색, 남의 닉네임은 흰색이다. 노란색은 `PlayerNameTag`의 My Color에서 바꾼다.
- `NameTag`는 `Model` 밖에 둔다. 무적일 때 깜빡이지 않고, 캐릭터 모델을 바꿔도 그대로 쓴다. 키가 다른 모델이면 `NameTag`의 높이를 맞춘다.
- 수풀 숨기처럼 캐릭터를 숨기는 기능은 `NameTag`도 같이 숨긴다.
- 대기실을 거치지 않은 테스트 씬에서는 닉네임이 비어 있다.
