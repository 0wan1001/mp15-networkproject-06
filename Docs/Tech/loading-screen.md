# 로딩창

## 한눈에
모두 함께 씬을 옮길 때 화면을 어둡게 가렸다가 다시 보여 준다. 게임으로 갈 때는 고른 맵의 그림과 이름을 띄운다.

| 파일 | 하는 일 |
|---|---|
| `Scripts/Network/LoadingScreen` | 호스트가 가릴 때와 보일 때를 정해 모두에게 알린다. `PlayerNumbers` 프리팹에 있다 |
| `Scripts/UI/LoadingScreenUI` | 어두워지고 밝아지는 연출, 맵 그림과 글자. `Prefabs/UI/LoadingScreen` 프리팹 |
| `Scripts/Network/SceneFlow` | `LoadForEveryone`이 `LoadingScreen`을 거쳐 씬을 옮긴다 |

## 흐름
| 이동 | 순서 |
|---|---|
| 대기실 → 게임 | 어두워짐(0.3초) → 맵 그림 → 모두 들어옴 → 인원 확인 → 밝아짐 → 카운트다운 |
| 게임 → 대기실 | 어두워짐 → 모두 들어옴 → 밝아짐. 그림은 없다 |
| 인원이 모자라 되돌아갈 때 | 가린 채로 대기실까지 간 뒤 밝아짐 |
| 로비 → 대기실 (방 만들기) | 가리지 않는다 |

맵 그림은 로딩이 빨리 끝나도 가리기 시작한 때부터 최소 1.5초는 보여 준다. 접속이 끝나면 `PlayerNumbers`와 함께 사라져서 로비가 가려지지 않는다.

## 쓰는 방법
```csharp
// 씬을 옮길 때는 지금처럼 이것만 부른다. 화면이 가려진 뒤에 옮긴다 (약 0.3초 뒤)
SceneFlow.LoadForEveryone(SceneFlow.Room);
```

## 지킬 것
- `LoadForEveryone`은 바로 옮기지 않는다. 부른 다음 줄에서 새 씬이 열렸다고 생각하면 안 된다.
- 게임 씬은 `MatchFlow`가 `RevealGameRoutine`을 불러야 보인다. 이 부분을 빼면 검은 화면에서 멈춘다.
- 시간은 코드 말고 프리팹에서 바꾼다. 어두워지는 시간은 `LoadingScreen` 프리팹, 최소 시간은 `PlayerNumbers` 프리팹에 있다.
- 맵을 추가하면 `LoadingScreenUI`의 맵 그림 목록에도 맵 번호 순서대로 넣는다.
