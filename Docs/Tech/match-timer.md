# 제한 시간과 게임 단계

## 목적
한 판의 단계(시작 전, 플레이, 연장, 종료)와 남은 시간을 모두에게 똑같이 보여 준다.
시간은 [게임 개요](../Design/00-게임-개요.md), 동기화는 [네트워크 동기화 명세](../Design/09-네트워크-동기화-명세.md)를 따른다.

## 구성
| 파일 | 하는 일 |
|---|---|
| `Assets/Scripts/Game/Match/MatchTimer` | 단계와 끝나는 시각. 호스트만 바꾼다 |
| `Assets/Scripts/Game/Match/GamePhase` | 단계 이름 |
| `Assets/Scripts/Game/Match/MatchTimeData` | 시간을 담는 데이터 |
| `Assets/Data/MatchTime.asset` | 실제 수치 (개인전 180초, 팀전 300초, 연장 60초) |
| `Assets/Scripts/Test/MatchTimerTestPanel` | 테스트 씬의 임시 버튼 |

## 흐름
| 지금 단계 | 일어난 일 | 다음 단계 |
|---|---|---|
| `Countdown` | 호스트가 `StartPlay` | `Playing` |
| `Playing` | 0초 → `OnTimeUp` → 호스트가 `StartOvertime` (1등 동점) | `Overtime` |
| `Playing`, `Overtime` | 0초 → `OnTimeUp` → 호스트가 `Finish` | `Finished` |

끝나는 시각만 단계마다 한 번 보낸다. 남은 시간은 각 PC가 서버 시각과의 차이로 계산한다.

## 쓰는 방법
```csharp
// 시간 글자
float seconds = _matchTimer.RemainingTime;      // 플레이나 연장 중이 아니면 0
bool isOvertime = _matchTimer.Phase == GamePhase.Overtime;

// 공격, 스킬, 칠하기를 막을 때
if (!_matchTimer.IsPlaying) return;

// 단계가 바뀐 순간: 모든 PC에서 불린다. 늦게 들어온 PC는 이미 지난 변경을 못 받으므로 처음에 Phase를 한 번 읽는다
_matchTimer.OnPhaseChanged += HandlePhaseChanged;
HandlePhaseChanged(_matchTimer.Phase);

// 0초가 된 순간: 호스트에서만 불린다. 게임 씬에서는 MatchResult와 이렇게 잇는다
if (_matchResult.TryFinish(players, paintableCellCount)) _matchTimer.Finish();
else _matchTimer.StartOvertime();
```

## 지킬 것
- `OnTimeUp`을 받으면 `StartOvertime`이나 `Finish` 중 하나를 꼭 부른다. 부르지 않으면 0초에 멈춘 채 `IsPlaying`이 계속 true다.
- 시간을 바꿀 때는 코드 말고 `MatchTime.asset`을 고친다.
- 게임 씬을 다시 열면 `Countdown`부터 다시 시작한다.

## 아직 없는 것
- `Game` 씬 연결. 지금은 `Assets/Scenes/SeungMin/SeungMin_TestScene`에서만 돈다
- 카운트다운과 `StartPlay` 부르기 (「게임 시작 처리」)
- 화면의 시간 글자 (「게임 화면 UI」)
