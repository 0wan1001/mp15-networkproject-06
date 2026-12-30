# 발밑 색 원

## 목적
캐릭터 발밑에 페인트 색 네온 고리를 켜서 누구인지, 팀전에서 우리 팀인지 알아보게 한다.

## 구성
| 파일 | 하는 일 |
|---|---|
| `Assets/Scripts/Game/Player/PlayerFootRing` | 파티클 색을 플레이어의 페인트 색으로 정하고 켬. `Player.prefab`에 붙어 있음 |
| `Player.prefab`의 `FootRing` | 파티클 세 개. `Glow`(번지는 색 빛, 천천히 밝아졌다 어두워짐), `Core`(흰 선, 지름 2.6m), `Spark`(떠오르는 빛 알갱이) |
| `Assets/Art/Characters/FootRing_*.png`, `.mat` | 파티클 그림과 머티리얼. 그림은 흰색이라 색을 입힐 수 있음 |

## 흐름
캐릭터가 생길 때 각 PC가 `RoomSlots`에서 색을 읽어 `Glow`와 `Spark`에 넣고 켠다. 게임 중에는 색이 바뀌지 않는다. 네트워크로 새로 보내는 값은 없다.

## 지킬 것
- `FootRing`은 `Model` 밖에 둔다. 캐릭터 모델을 바꿔도 그대로 쓰고, 무적일 때 깜빡이지 않는다.
- `Glow`와 `Spark`의 Play On Awake는 꺼 둔다. 켜면 색을 정하기 전에 흰 입자가 나온다.
- `Core`를 지우지 않는다. 자기 페인트 위에서는 빛 색이 바닥과 같아서 흰 선으로 알아본다.
- 빛 번짐은 그림에 그려져 있다. 화면 전체 Bloom은 쓰지 않는다.
- 크기는 `Glow`와 `Core`의 Start Size를 같은 값으로 바꾼다. 흰 선 지름은 Start Size × 0.7이다. `Spark`의 Shape Radius도 흰 선 반지름에 맞춘다.
- 수풀 숨기처럼 캐릭터를 숨기는 기능은 `FootRing`도 같이 숨긴다.
- 대기실을 거치지 않은 테스트 씬에서는 고리가 흰색이다.
