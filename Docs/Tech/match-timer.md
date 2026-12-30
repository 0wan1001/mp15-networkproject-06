# 제한 시간과 게임 단계

## 목적
한 판의 단계(시작 전, 플레이, 연장, 종료)와 남은 시간을 모두에게 똑같이 보여 준다.
시간은 [게임 개요](../Design/00-게임-개요.md), 동기화는 [네트워크 동기화 명세](../Design/09-네트워크-동기화-명세.md)를 따른다.

## 구성
| 파일 | 하는 일 |
|---|---|
| `Assets/Scripts/Game/Match/MatchTimer` | 단계와 끝나는 시각. 호스트만 바꾼다 |
| `Assets/Scripts/Game/Match/MatchFlow` | 모두 들어오면 카운트다운을 하고 시간을 시작한다. 0초에 결과나 연장으로 잇는다. 한 사람이나 한 팀만 남으면 바로 끝낸다. 진행은 호스트만 하고, 다른 PC는 판이 시작된 것만 전적에 알린다 |
| `Assets/Scripts/Game/Match/MatchReturn` | 결과창에서 확인한 사람을 세고 모두 대기실로 옮긴다. 옮기는 것은 호스트만 한다 |
| `Assets/Scripts/UI/ResultConfirmUI` | [확인]을 누르면 호스트에게 알리고 "대기 중 1/4"를 보여 준다 |
| `Assets/Scripts/UI/MatchCountdownUI` | 시작 전에 화면 가운데 띠로 3, 2, 1과 이기는 방법을 보여 준다 (`UI_Game_Countdown`) |
| `Assets/Scripts/UI/MatchTimeUI` | 게임 화면 위쪽의 시간. 30초부터 빨간색, 10초부터 흔들림 (인스펙터에서 바꿈) |
| `Assets/Scripts/Game/Match/GamePhase` | 단계 이름 |
| `Assets/Scripts/Game/Match/MatchTimeData` | 시간을 담는 데이터 |
| `Assets/Data/MatchTime.asset` | 실제 수치 (카운트다운 3초, 개인전 180초, 팀전 300초, 연장 60초, 결과창 15초) |
| `Assets/Scripts/Test/MatchTimerTestPanel` | 테스트 씬의 임시 버튼 |

## 흐름
| 지금 단계 | 일어난 일 | 다음 단계 |
|---|---|---|
| `Countdown` | 모두 게임 씬에 들어옴 → 호스트의 `MatchFlow`가 `StartCountdown` → 3초 뒤 `StartPlay` | `Playing` |
| `Countdown` | 로딩이나 카운트다운 중에 나가서 인원이 모자람 → 모두 대기실로 | 없음 |
| `Playing` | 0초 → `OnTimeUp` → 호스트가 `StartOvertime` (1등 동점) | `Overtime` |
| `Playing`, `Overtime` | 0초 → `OnTimeUp` → 호스트가 `Finish` | `Finished` |
| `Playing`, `Overtime` | 누가 나가서 한 사람이나 한 팀만 남음 → 남은 쪽 승리로 결과를 보내고 `Finish` | `Finished` |

결과가 나온 뒤에는 접속한 사람이 모두 [확인]을 누르거나 15초가 지나면 함께 대기실로 간다. 방, 팀, 캐릭터, 색은 그대로이고 준비만 풀린다. 입장도 다시 열린다.

로딩은 최대 30초 기다린다 (`NetworkManager` 프리팹의 `Load Scene Time Out`. 대기실로 돌아갈 때도 같은 값을 쓴다). 그때까지 못 들어온 사람은 내보내고, 남은 인원이 시작 조건에 안 맞으면 모두 대기실로 돌아간다. 왼쪽 위 테스트용 [게임 시작] 버튼으로 왔을 때는 혼자서도 시험할 수 있게 인원을 확인하지 않는다.

시작 전과 끝난 뒤에는 `MatchTimer.IsActionBlocked`가 true라서 이동, 공격, 장전이 막힌다. 스킬처럼 새로 만드는 행동도 이 값을 확인한다. 타이머가 없는 테스트 씬에서는 막지 않는다.

끝나는 시각만 단계마다 한 번 보낸다. 카운트다운도 끝나는 시각으로 보낸다. 남은 시간은 각 PC가 서버 시각과의 차이로 계산한다.

## 쓰는 방법
```csharp
// 시간 글자
float seconds = _matchTimer.RemainingTime;      // 플레이나 연장 중이 아니면 0
bool isOvertime = _matchTimer.Phase == GamePhase.Overtime;

// 이동, 공격, 스킬을 막을 때 (타이머가 없는 테스트 씬에서는 막지 않는다)
if (MatchTimer.IsActionBlocked) return;

// 단계가 바뀐 순간: 모든 PC에서 불린다. 늦게 들어온 PC는 이미 지난 변경을 못 받으므로 처음에 Phase를 한 번 읽는다
_matchTimer.OnPhaseChanged += HandlePhaseChanged;
HandlePhaseChanged(_matchTimer.Phase);

// 0초가 된 순간: 호스트에서만 불린다. 게임 씬에서는 MatchFlow가 MatchResult와 이렇게 잇는다
if (_result.TryFinish(_score.GetMatchPlayers(), _score.PaintableCellCount)) _timer.Finish();
else _timer.StartOvertime();
```

## 지킬 것
- `OnTimeUp`을 받으면 `StartOvertime`이나 `Finish` 중 하나를 꼭 부른다. 부르지 않으면 0초에 멈춘 채 `IsPlaying`이 계속 true다.
- 시간을 바꿀 때는 코드 말고 `MatchTime.asset`을 고친다.
- 게임 씬을 다시 열면 `Countdown`부터 다시 시작한다.

## 아직 없는 것
- 로딩을 기다리는 동안의 안내와 화면을 어둡게 하는 연출
- 결과는 0초의 점수로 정해진다. 0초에 날아가던 총알이 그 뒤에 칠해도 바뀌지 않는다
- 0초에 아직 퍼지고 있는 얼룩은 점수에 들어가지 않는다
