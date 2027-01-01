# 로그인과 회원가입

## 목적
타이틀에서 이메일로 가입하고 로그인해서 로비로 간다. 못 하면 이유를 알려 준다.
규칙은 [계정·전적 명세](../Design/11-계정-전적-명세.md)를 따른다.

## 구성
| 파일 (`Assets/Scripts/`) | 하는 일 |
|---|---|
| `Network/PlayerAccount` | 가입, 로그인, 내 닉네임, 계정 ID, 실패 문구, Firebase에 요청 보내기. 전적은 [전적 저장](player-record.md), 닉네임 바꾸기는 [내 프로필](player-profile.md) |
| `UI/TitleUI`, `LoginPopup`, `SignUpPopup` | `Title` 씬의 버튼과 팝업 |
| `UI/InputTabMover` | 로그인과 회원가입 팝업에서 Tab은 다음 입력칸, Shift+Tab은 앞 입력칸으로 간다. 끝에서는 반대쪽 끝으로 돈다 |
| `UI/NoticePopup` | 실패와 가입 완료 안내. 확인을 누른 뒤 할 일을 넘길 수 있다 |
| `UI/LobbyLogoutUI` | 로비 설정창의 [로그아웃]. 확인 팝업(`UI_Lobby_PopupLogout`)을 열고, 확인하면 로그아웃하고 타이틀로 간다 |
| `UI/QuitPopup` | 게임 종료 확인 팝업. 프리팹 `Assets/Prefabs/UI/QuitPopup.prefab`을 `Title`과 `Lobby` 씬이 같이 쓴다. 에디터에서는 종료를 눌러도 꺼지지 않는다 |

## 로그인이 두 개다
| 로그인 | 쓰는 곳 | 플레이어에게 보이나 |
|---|---|---|
| Firebase (이메일, 비밀번호) | 계정, 닉네임 | 보임 |
| Unity 익명 로그인 (`SignInAsync`) | 방 만들기와 입장 | 안 보임. `RoomService`가 부른다 |

## 쓰는 방법
```csharp
AccountResult result = await PlayerAccount.LogInAsync(email, password);
if (result != AccountResult.Success) text = PlayerAccount.GetMessage(result); // 예외는 나지 않는다
string nickname = PlayerAccount.Nickname; // 가입할 때 정한 닉네임. Firebase 계정의 DisplayName에 있다
```

## 이메일 저장
- 로그인 팝업의 [이메일 저장]을 체크하고 로그인하면, 다음에 팝업을 열 때 이메일이 채워져 있고 비밀번호 칸이 선택된다. 처음에는 체크가 꺼져 있다.
- 로그인에 성공했을 때만 저장한다. 체크를 끄고 로그인하면 전에 저장한 이메일을 지운다. 회원가입으로 들어갈 때는 저장하지 않는다.
- `LoginPopup`이 `PlayerPrefs`의 `LoginEmail`에 적는다. 이 PC에만 남는다.

## 자동 로그인
- 로그인 팝업의 [자동 로그인]을 체크하고 로그인하면, 다음부터 [게임 시작]을 누를 때 팝업 없이 로비로 간다. 처음에는 체크가 꺼져 있다.
- 비밀번호는 저장하지 않는다. Firebase는 원래 로그인을 PC에 남겨 두고, 우리는 켜 둔 계정의 ID만 `PlayerPrefs`의 `AutoLoginUserId`에 적는다.
- `TitleUI`가 `PlayerAccount.LogInAutomaticallyAsync()`를 부른다. 남은 로그인이 켜 둔 계정과 같은지 보고, 서버에서 계정을 다시 확인한 뒤에 들어간다.
- 체크를 끄고 로그인하거나, 새로 가입하거나, 로그아웃하면 꺼진다.

| 안 될 때 | 하는 일 |
|---|---|
| 서버에 연결하지 못함 | 안내하고 로그인 팝업을 연다. 설정은 남는다 |
| 계정이 없어졌거나 비밀번호가 바뀜 | "다시 로그인해 주세요"라고 안내하고 로그인 팝업을 연다 |

에디터의 가상 플레이어(Multiplayer Play Mode)에서는 자동 로그인을 쓰지 않고, 체크해도 저장하지 않는다. 모두 같은 계정으로 들어갈 수 있기 때문이다.

## 로그아웃
`PlayerAccount.LogOut()`을 부르고 바로 타이틀로 간다. 나머지는 뒤에서 한다.
1. 닉네임, 계정 ID, 친구 목록, #숫자를 바로 비우고 자동 로그인을 끈다.
2. 저장 중인 전적과 로비 표시(`lobbyUsers`) 지우기를 최대 5초 기다린다. 로그아웃한 뒤에는 앞 계정의 자리에 적을 수 없기 때문이다.
3. Firebase에서 로그아웃한다. 바로 다시 로그인하면 이것이 끝날 때까지 기다린 뒤에 로그인한다.

저장한 이메일과 환경 설정은 남는다. 방 접속용 Unity 로그인도 계정과 상관없어서 그대로 둔다.

## 처음 받는 사람
1. Firebase 패키지는 저장소의 `GooglePackages/`에 있다. Git LFS로 받는다.
2. 처음 열 때 유니티에 **Missing Signature** 창이 뜰 수 있다. 구글 패키지에 Unity 서명이 없다는 경고다. 계속하면 된다.
3. Firebase 설정 파일 `google-services.json`은 저장소에 없다. 영환에게 받아 `Assets/`에 넣는다. 없으면 가입과 로그인이 안 된다. 파일 안에 `firebase_url`이 없으면 예전 파일이라 전적이 저장되지 않는다. 새로 받는다.
4. `Title`에서 Play. 로그인 없이 시험하려면 왼쪽 위 테스트용 **로비로** 버튼을 누른다. 임시 닉네임이 된다.

## 지킬 것
- 계정마다 다른 값을 `static`에 두면 `PlayerAccount.LogOut`에서 비운다. 늦게 끝나는 요청은 그사이 계정이 바뀌었는지 확인한다.
- 비밀번호 규칙은 `PlayerAccount`의 `PasswordPattern`, 회원가입 팝업의 안내 글자, Firebase 콘솔의 비밀번호 정책 세 곳이 같아야 한다.
- 비밀번호를 저장하거나 로그에 남기지 않는다.
- PC용 Firebase는 틀린 비밀번호와 없는 이메일을 이유 없이 `AuthError.Failure`로 준다. 그래서 로그인할 때의 `Failure`는 "이메일 또는 비밀번호가 틀렸습니다"로 안내한다.
- PC용 Firebase는 연결에 한 번 실패하면 인터넷이 돌아와도 답을 주지 않고, 에디터도 Play를 끝낼 때 멈춘다. 그래서 `PlayerAccount`가 서버에 닿는지 먼저 확인한 뒤에만 Firebase를 부른다. Firebase를 부르는 코드를 더할 때는 `PlayerAccount.SendAsync`를 거친다.
- Firebase 준비 확인(`CheckAndFixDependenciesAsync`)이 도는 동안 다른 요청이 Firebase를 부르면 그 요청이 실패한다. 그래서 `PlayerAccount`가 한 번만 확인하고 요청들이 결과를 같이 쓴다. 다른 곳에서 따로 부르지 않는다.
- 15초 동안 답이 없으면 "서버에 연결하지 못했습니다"로 끝낸다.
- Firebase 패키지 버전은 App, Auth, Database를 똑같이 맞춘다.

## 아직 없는 것
- 이메일 인증, 비밀번호 찾기, 닉네임 뒤 `#숫자`
- Firebase Unity SDK의 Windows 지원은 공식 문서상 개발용 베타다. 스토어에 낼 때는 다시 정해야 한다
