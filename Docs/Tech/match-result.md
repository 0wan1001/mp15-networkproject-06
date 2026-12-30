# 승패 판정과 결과창

## 목적
시간이 끝나면 호스트가 칸 수로 승패를 정해 모두에게 한 번 보내고, 각 PC는 받은 값만 보여 준다.
규칙은 [게임 개요](../Design/00-게임-개요.md)와 [페인트 명세](../Design/08-페인트-명세.md) 7번, 동기화는 [네트워크 동기화 명세](../Design/09-네트워크-동기화-명세.md)를 따른다.

## 구성
| 파일 | 하는 일 |
|---|---|
| `Assets/Scripts/Game/Result/MatchResult` | 판정을 시작하고 결과를 모두에게 보냄. `Game` 씬의 `MatchResult` 오브젝트 |
| `Assets/Scripts/Game/Result/MatchJudge` | 순위, 승패, 동점, 퍼센트, 기여도 계산 |
| `Assets/Scripts/Game/Result/MatchData` | 넣는 값 `MatchPlayer`, 보내는 값 `ResultRow`, 승패 `MatchOutcome` |
| `Assets/Scripts/UI/ResultUI`, `ResultRowUI` | 결과창과 한 사람 줄. `Game` 씬의 `UI_Result` |
| `Assets/Scripts/Test/ResultTestPanel` | 임시 숫자로 결과를 띄우는 버튼. **진짜 점수가 연결되면 지움** |

## 규칙
| 상황 | 처리 |
|---|---|
| 1등이 한 명(팀) | 1등은 승리, 나머지는 패배 |
| 1등이 동점 | 결과를 보내지 않고 연장 1번 |
| 연장 뒤에도 1등이 동점 | 동점인 1등만 무승부, 나머지는 패배 |
| 1등이 아닌 사람끼리 동점 | 같은 등수, 다음 등수는 건너뜀 (1, 2, 2, 4). 연장 없음 |

- 퍼센트가 아니라 칸 수로 비교한다. 팀전은 팀원 칸 수를 더해서 비교한다.
- 퍼센트와 기여도는 정수로 반올림한다. 팀 스코어가 0이면 기여도는 0%다.

## 쓰는 방법
```csharp
// 남은 시간이 0이 됐을 때: 호스트에서 부른다. players에는 방에 남은 사람을 모두 넣는다.
if (_matchResult.TryFinish(players, paintableCellCount))
    // 결과를 보냄. 게임 단계를 "종료"로 바꾼다.
else
    // 1등 동점. 단계를 "연장"으로 바꾸고, 1분 뒤 0초가 되면 TryFinish를 다시 부른다.

// 결과창에서 [확인]을 눌렀을 때. ResultConfirmUI가 구독해서 대기실로 돌아간다 (match-timer.md)
_resultUI.OnConfirmClicked += Confirm;
```

| 이어서 할 사람 | 할 일 |
|---|---|
| 승민 | 0초에 `TryFinish` 부르기, 연장 1분 타이머, `OnConfirmClicked`로 대기실 복귀, 슬롯의 팀·닉네임·색 넘기기 |
| 경민 | 플레이어별 칸 수와 스코어, 칠할 수 있는 전체 칸 수를 읽을 수 있게 하기 |

## 지킬 것
- 연장을 했는지는 `MatchResult`가 기억하므로 부르는 쪽에서 따로 세지 않는다. 게임 씬을 다시 열면 처음부터 센다.
- 마지막 칠하기가 결과보다 먼저 도착해야 한다. 칠하기 RPC는 `MatchResult`와 같은 네트워크 오브젝트에 붙인다.
- 결과창 그림은 `Assets/ThirdParty/PaintUI/`를 쓴다. 없으면 `PaintUI.unitypackage`를 받아 넣는다.

## 아직 없는 것
- 진짜 점수, 제한 시간, 팀 정보 연결. 지금은 임시 버튼으로만 결과가 뜬다.
- 캐릭터 얼굴 그림(지금은 사람 아이콘)
