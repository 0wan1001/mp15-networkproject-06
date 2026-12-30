# 게임 중 설정창과 나가기 경고

## 한눈에
게임 중에 ESC 키나 오른쪽 위 톱니바퀴 버튼으로 환경 설정을 연다. 여기서 [게임 나가기]를 누르면 경고창이 뜨고, 나가면 패배로 저장한 뒤 로비로 간다.

| 파일 | 하는 일 |
|---|---|
| `Scripts/UI/GameSettingsUI` | 게임 씬의 `UI_GameSettings`. ESC와 버튼으로 창을 여닫는다 |
| `Scripts/UI/SettingsPopup` | 탭 바꾸기와 닫기. `Prefabs/UI/SettingsPopup` 프리팹이고 로비와 대기실도 같이 쓸 예정이다 |
| `Scripts/UI/GameLeavePopup` | 나가기 경고창. `Prefabs/UI/GameLeavePopup` 프리팹이다. 방장과 참가자의 설명이 다르다 |

## 동작
- 플레이와 연장 중에만 열린다. 카운트다운과 결과창에서는 톱니바퀴 버튼도 숨긴다.
- 게임이 끝나거나, 나가기 시작하거나, 접속이 끊기면 열린 창이 저절로 닫힌다.
- 창을 연 사람만 이동, 공격, 장전이 막힌다. 게임은 계속되므로 상대는 그대로 움직이고, 나를 맞힐 수도 있다.
- 조작은 `PlayerInputHandler`가 쓰는 입력 액션을 꺼서 막는다. 스킬이나 아이템 키가 생기면 `UI_GameSettings`의 `Blocked Actions`에 추가한다. 몸이 마우스 쪽으로 도는 것은 막지 않는다.
- 조준점이 마우스 화살표를 숨기므로, 창이 열린 동안에는 조준점을 끈다.

## 아직 모양만 있는 것
볼륨, 해상도, 화면 모드, 마우스 감도, 되돌리기, 적용은 눌러도 반응하지 않는다. 프리팹에서 `Interactable`을 꺼 두었다. 기능을 만들 때 켠다.

## 다른 화면에 붙일 때
```csharp
_settingsPopup.Open();
_settingsPopup.OnExitClicked += OpenLogoutPopup; // 왼쪽 아래 빨간 버튼
```
로비에서는 빨간 버튼의 글자(`BtnExit/Label`)를 「로그아웃」으로 바꾸고, 게임 안내(`Notice`)를 끈다.
