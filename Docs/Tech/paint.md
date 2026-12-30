# 페인트 (액체 물튀김과 칠하기)

## 목적
날아가는 페인트 덩어리가 바닥·벽·경사면에서 3D로 터지고, 흘러내리고, 색으로 남는다.
기본 공격(`Bullet`)이 끝난 자리에 터진다. 칠할 곳은 호스트가 정하고, 그 정보를 받은 모든 PC가 같은 얼룩을 그린다.

## 구성
| 파일 (`Assets/Scripts/Game/Paint/`) | 하는 일 |
|---|---|
| `PaintManager` | 시작점. 날리기, 터뜨리기, 칠하기, 조회, 지우기. 씬에 하나 |
| `PaintSurface` | 칠할 수 있는 표면에 붙인다. 칠 텍스처와 판정 칸을 가진다 |
| `MapPaint` | 고른 맵이 뜨면 바닥, 벽, 장애물을 칠할 수 있게 연결한다 |
| `PaintWall`, `PaintProjection` | 맵 벽의 충돌 모양과 같은 판을 만들어 칠하고, 그 칠을 보이는 모양 위에 비춘다 |
| `PaintWeapon` | 쏘는 쪽. 발사 간격과 방향 |
| `BulletPaint` | 총알이 끝났다는 알림(`PlayerAttack.OnPaintRequested`)을 받아 그 자리를 찾고, 모든 PC에 보내서 터뜨린다. 씬에 하나 |
| `PaintSettings` | 조절하는 값 전부 (`Assets/Data/PaintSettings.asset`) |
| `PaintProjectiles`, `PaintSplashes`, `PaintDroplets`, `PaintDrips` | 날아가는 덩어리, 3D 물튀김, 작은 방울, 흐르는 줄기 |
| `PaintHit`, `PaintStroke` | 부딪힌 정보, 칠하는 모양 하나 |
| `PaintMeshes`, `PaintInstancer`, `PaintRandom` | 메시 만들기, 한꺼번에 그리기, 씨앗 난수 |
| `Paint*.shader`, `*.hlsl` | 덩어리, 물튀김, 표면, 텍스처에 칠하기 |

## 흐름
`PaintWeapon` → `PaintManager.Launch` → 부딪힘 → `Splat` → 물튀김·방울·줄기 시작 (벽 끝을 넘어간 부분은 뒤로 떨어져 바닥을 칠한다) → 퍼지는 모양을 `PaintSurface` 텍스처에 칠하고, 다 퍼지면 판정 칸의 주인을 바꾼다.

총알은 `Bullet`이 끝남 → `PlayerAttack.OnPaintRequested`(호스트에서만) → `BulletPaint` → `SplatRpc`(모든 PC) → `Splat` 순서다.

### 다른 PC로 보내기
| 보내는 값 | 쓰는 곳 |
|---|---|
| 위치, 표면 방향, 튀는 방향과 속도, 덩어리 크기 | 얼룩의 자리와 모양 |
| 플레이어 번호 | 각 PC가 이 번호로 색을 찾는다. 색은 보내지 않는다 |
| 모양 번호 (`Seed`) | 같으면 얼룩 모양도 같다 |
| 칠할 수 있는 표면인지 | 자국을 남길지 |

- 빠지지 않고 순서가 지켜지는 방식(Reliable RPC)으로 보낸다. 순서가 바뀌면 덧칠한 색이 달라진다.
- 큰 얼룩은 모든 PC에서 같다. 작은 방울과 흐르는 줄기는 자리가 조금 다를 수 있고, 점수에는 들어가지 않는다.
- `PaintManager.Splat`을 직접 부르면 그 PC에만 칠해진다.
- **기획서와 다른 점:** `08-페인트-명세.md` 3번은 바닥의 x, z 좌표와 각도만 보내게 되어 있다. 벽에도 터뜨리려고 높이와 방향을 더 보낸다.
- 벽에 맞은 총알은 바닥이 더 가까워도 벽을 칠한다.
- 칠하는 반지름은 캐릭터 능력치의 `PaintRadius`(m)다. `PaintSettings`의 Splash > Radius를 바꿔도 총알로 칠하는 크기는 그대로다.
- 색은 대기실에서 정한 색(`RoomSlots`)이다. 방 없이 테스트할 때는 `PaintSettings`의 색을 번호 순서로 쓴다. `PaintManager.GetPlayerColor(번호)`로 읽는다.

### 맵의 벽과 장애물
맵의 벽은 충돌 모양(보이지 않는 상자)과 보이는 모양이 따로 있고, 보이는 모양은 외부 에셋이라 두 번째 UV가 없다. 그래서 맵이 뜰 때 충돌 모양과 같은 판을 만들어 거기에 칠하고, 셰이더가 그 칠을 보이는 모양 위에 비춘다. 맵 프리팹과 외부 에셋은 고치지 않는다.
- 트리거가 아닌 충돌체는 모두 자동으로 칠해진다. 맵에 새 장애물을 넣을 때 따로 할 일은 없다.
- 바닥에서 4m 높이까지, 충돌 모양에서 0.6m 안에 있는 보이는 모양에만 비춘다.
- 수풀, 비치는 것(빛 번짐), 움직이는 것에는 비추지 않는다.
- 벽에 칠한 것은 점수에 들어가지 않는다. [맵 점수 계산](paint-score.md)

- 색은 표면마다 텍스처 하나에 쌓는다. 쏠 때마다 오브젝트가 늘지 않는다.
- 같은 색은 이어지고, 다른 색은 섞이지 않고 덮는다.
- 빈 곳이나 다른 색과 맞닿은 가장자리에만 흰 테두리를 그린다. 같은 색끼리 이어진 안쪽에는 없다. 화면에만 그리는 것이라 판정은 바뀌지 않는다.
- 판정은 0.25m 칸으로 CPU에서 한다. 그림과 같은 식을 쓴다.

## 쓰는 방법
1. 씬에 `Assets/Prefabs/Paint/PaintManager.prefab`을 놓고 `Camera`를 연결한다.
2. 기본 공격으로 칠하려면 빈 오브젝트에 `NetworkObject`와 `BulletPaint`를 붙이고 `PaintManager`를 연결한다. `NetworkObject`가 없으면 칠해지지 않는다.
3. 칠할 물체에 `PaintSurface`를 붙인다. 붙이지 않은 물체는 칠해지지 않는다.
4. 그 물체의 모델 설정에서 **Generate Lightmap UVs**와 **Read/Write**를 켠다. Collider도 필요하다. Unity 기본 큐브는 UV가 맞지 않아 쓸 수 없다.

| 하고 싶은 것 | 부르는 것 |
|---|---|
| 쏘기 | `PaintWeapon.TryFireAt(목표)`, `FireCharged(힘, 각도)` |
| 바로 터뜨리기 | `PaintManager.Splat(hit)` |
| 누구 색인지 보기 | `TryGetPaint(위치, 표면 방향, out 색, out 플레이어 번호)` |
| 칠한 넓이 (벽 포함) | `GetAreas(areas)` |
| 바닥 점수와 비율 | `PaintScore`. [맵 점수 계산](paint-score.md) |
| 모두 지우기 | `Clear()` |
| 터질 때 소리·흔들림 | `OnSplatted` 이벤트 |
| 큰 얼룩이 다 퍼진 모양 | `OnSplatSpread` 이벤트 |

## 테스트하는 방법
`Assets/Scenes/Rauald/PaintTest.unity`를 열고 플레이한다. (`Test.unity`는 넓은 바닥과 벽만 있는 버전)

| 키 | 동작 |
|---|---|
| WASD, 마우스 | 이동, 바라보기 |
| 왼쪽 클릭 (누르고 있으면 연사) | 마우스 위치로 쏘기 |
| 스페이스 (누르고 있다가 떼기) | 게이지만큼의 힘으로 쏘기 |
| Tab | 색 고르기. 열려 있으면 이동·발사가 막힌다 |
| 1~3 | 캐릭터 능력치 바꾸기 |
| R / T / L / F1 | 지우기 / 느린 화면 / 어두운 조명 / 정보창 숨기기 |

실제 캐릭터와 총알은 `BulletPaintTest.unity`를 열고 플레이한다. 바로 혼자 호스트가 된다. WASD로 움직이고, 왼쪽 클릭으로 쏘고, R로 장전한다.

## 자주 바꾸는 값 (`PaintSettings.asset`)
| 바꾸고 싶은 것 | 값 |
|---|---|
| 얼룩 크기 | Splash > Radius (덩어리 반지름의 배율) |
| 물튀김 높이, 뾰족한 가지 수 | Splash > Crown Height, Spike Count |
| 퍼지는 시간 | Splash > Duration (초) |
| 작은 물방울 켜고 끄기 | Droplet > Is Enabled |
| 벽 끝을 넘어간 페인트의 빠르기, 떨어지는 덩어리 수 | Splash > Overhang Speed, Overhang Drops |
| 튀는 방울 수 | Droplet > Count |
| 벽에서 흐르는 양, 길이, 속도 | Drip > Count, Length, Speed |
| 흰 테두리 두께 (0이면 없음) | Material > Outline Width |
| 광택 | Material > Smoothness, Specular |
| 느릴 때 | Optimization > Effect Quality, Max Droplets, Max Texture Size 낮추기 |

## 지킬 것
- `PaintStroke.GetOutline`과 `PaintShape.hlsl`의 `PaintOutline`은 같은 식이어야 한다. 한쪽만 고치면 그림과 판정이 어긋난다.
- `PaintSurface`는 움직이지 않는 물체에만 쓴다.

## 한계와 아직 없는 것
- 얇은 벽 바로 앞 **바닥**에 터뜨리면 벽 뒤쪽 바닥까지 칠이 이어진다. 벽 뒷면은 칠해지지 않는다.
- 받은 칠하기를 목록으로 저장했다가 다시 그리기. 맵이 뜨기 전에 온 페인트는 그 PC에 칠해지지 않는다. 모두 로딩될 때까지 기다리는 기능이 생기면 해결된다.
- 맵 벽은 충돌 모양과 보이는 모양이 많이 다르면(바위, 난간) 자국이 끊기거나 늘어나 보일 수 있다.
