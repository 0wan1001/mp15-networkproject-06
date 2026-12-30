# 전적 저장

## 목적
한 판이 끝나면 각자 PC가 자기 전적만 Firebase Realtime Database에 저장하고, 결과창에 저장 상태를 보여 준다.
규칙은 [계정·전적 명세](../Design/11-계정-전적-명세.md) 5~7번을 따른다.

## 구성
| 파일 (`Assets/Scripts/`) | 하는 일 |
|---|---|
| `Network/PlayerRecord` | 한 판을 전적에 더하기, 다시 시도, 중복 막기 |
| `Network/PlayerAccount` | 로그인한 계정 ID(`UserId`), 인터넷 확인과 15초 제한(`SendAsync`) |
| `UI/ResultUI` | 결과를 받으면 저장을 부르고 상태 글자를 바꿈. `Game` 씬의 `UI_Result/Window/UI_Result_TxtSave` |

## 저장 모양
`users/{계정 ID}/record`

| 이름 | 내용 |
|---|---|
| `games`, `wins`, `losses`, `draws` | 판 수, 승, 패, 무. 아직 0인 항목은 값이 없다. 없으면 0으로 본다 |
| `totalScore` | 결과창에 나온 내 스코어의 합 |
| `lastMatchId` | 마지막으로 저장한 판의 번호 |

데이터베이스 규칙은 로그인한 사람이면 읽을 수 있고, 쓰기는 자기 것만 된다. Firebase 콘솔에서 관리한다.

## 쓰는 방법
```csharp
if (PlayerAccount.UserId == null) return; // 로그인하지 않은 사람은 저장하지 않는다
bool isSaved = await PlayerRecord.SaveMatchAsync(matchId, outcome, score); // 예외는 나지 않는다
```

## 지킬 것
- 판 번호(`matchId`)는 각자 PC가 만든다. 자기 전적에만 쓰므로 PC끼리 맞출 필요가 없다. 같은 판은 같은 번호로 불러야 한 번만 더해진다.
- 답이 늦어 실패로 보였던 저장이 나중에 들어갈 수 있다. 그래서 읽고 쓰기를 따로 하지 않고 트랜잭션으로 번호를 확인하며 더한다.
- Firebase는 `PlayerAccount.SendAsync`를 거쳐서 부른다. 이유는 [로그인과 회원가입](login.md)에 있다.
- 로그인한 채로 `Game` 씬의 테스트용 결과 버튼을 누르면 가짜 결과도 내 전적에 저장된다. 시험용 계정으로 누른다.
- 저장은 대기실로 돌아가도 끝까지 진행된다. 게임을 끄면 멈춘다.

## 아직 없는 것
- 중간에 나가거나 끊긴 판의 패배 저장, 상대가 모두 나갔을 때의 승리 저장
- 전적을 보여 주는 화면
