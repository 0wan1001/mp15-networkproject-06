# 전적 저장

## 목적
한 판이 끝나면 각자 PC가 자기 전적만 Firebase Realtime Database에 저장하고, 결과창에 저장 상태를 보여 준다.
중간에 나가거나 끊긴 판은 패배로 저장한다.
규칙은 [계정·전적 명세](../Design/11-계정-전적-명세.md) 5~7번을 따른다.

## 구성
| 파일 (`Assets/Scripts/`) | 하는 일 |
|---|---|
| `Network/PlayerRecord` | 한 판을 전적에 더하기, 전적 읽기, "게임 중" 표시, 다시 시도, 중복 막기 |
| `Network/PlayerAccount` | 로그인한 계정 ID(`UserId`), 인터넷 확인과 15초 제한(`SendAsync`) |
| `UI/ResultUI` | 결과를 받으면 저장을 부르고 상태 글자를 바꿈. `Game` 씬의 `UI_Result/Window/UI_Result_TxtSave` |

## 저장 모양
`users/{계정 ID}/record`

| 이름 | 내용 |
|---|---|
| `games`, `wins`, `losses`, `draws` | 판 수, 승, 패, 무. 아직 0인 항목은 값이 없다. 없으면 0으로 본다 |
| `totalScore` | 결과창에 나온 내 스코어의 합 |
| `lastMatchId` | 마지막으로 저장한 판의 번호 |
| `playingMatchId` | "게임 중" 표시. 지금 하는 판의 번호. 판이 끝나면 지운다 |

데이터베이스 규칙은 로그인한 사람이면 읽을 수 있고, 쓰기는 자기 것만 된다. Firebase 콘솔에서 관리한다.

## 중간에 나간 판
| 언제 | 부르는 곳 | 하는 일 |
|---|---|---|
| 플레이 시작 | `MatchFlow` → `StartMatch` | 판 번호를 만들고 표시를 저장. 로비에서 처리하지 못한 표시가 있으면 먼저 패배로 더함 (안내 없음) |
| 결과를 받음 | `ResultUI` → `SaveMatchAsync` | 결과를 더하고 표시를 지움 |
| 직접 나감 | `RoomService.LeaveMatchAsync` → `LoseMatchAsync` | 패배(스코어 0)를 더하고 표시를 지움. 한 번만 시도 |
| 참가자의 접속이 끊김 | `RoomService` → `CancelMatch` | 표시만 지움. 한 번만 시도. 내 인터넷이 끊긴 것이면 실패해서 표시가 남는다 |
| 방장의 접속이 끊김, 강제 종료, 창 닫기 | 없음 | 표시가 남는다 |
| 로비에 들어옴 | `LobbyUI` → `SettleMatchAsync` | 표시가 남아 있으면 패배(스코어 0)를 더하고 안내를 띄움 |

## 쓰는 방법
```csharp
await RoomService.LeaveMatchAsync(); // 게임 화면의 나가기. 패배 저장과 로비 이동까지 한다. 최대 15초쯤 걸리므로 버튼을 잠근다
bool isSaved = await PlayerRecord.SaveMatchAsync(outcome, score); // 예외는 나지 않는다. 로그인하지 않았으면 false
```

## 지킬 것
- 판 번호는 각자 PC의 `StartMatch`가 만든다. 자기 전적에만 쓰므로 PC끼리 맞출 필요가 없다. 같은 판은 여러 번 저장해도 한 번만 더해진다.
- 게임 화면에서 나갈 때는 `RoomService.LeaveAsync`가 아니라 `LeaveMatchAsync`를 부른다. `LeaveAsync`만 부르면 로비에서 끊긴 판처럼 안내가 뜬다.
- 답이 늦어 실패로 보였던 저장이 나중에 들어갈 수 있다. 그래서 읽고 쓰기를 따로 하지 않고 트랜잭션으로 번호를 확인하며 더한다.
- Firebase는 `PlayerAccount.SendAsync`를 거쳐서 부른다. 이유는 [로그인과 회원가입](login.md)에 있다.
- 로그인한 채로 `Game` 씬의 테스트용 결과 버튼을 누르면 가짜 결과도 내 전적에 저장된다. 시험용 계정으로 누른다.
- 저장은 대기실로 돌아가도 끝까지 진행된다. 게임을 끄면 멈추고, 표시가 남아 다음에 패배가 된다.
- 방장의 테스트용 [대기실로] 버튼으로 끝낸 판은 결과가 없어서 표시가 남는다. 로그인한 채로 누르면 로비에서 패배가 된다.

전적을 보여 주는 화면은 [내 프로필](player-profile.md)에 있다.
