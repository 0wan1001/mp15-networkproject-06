# 환경 설정과 게임 나가기 경고

## 한눈에
로비, 대기실, 게임 중에 ESC 키나 오른쪽 위 톱니바퀴 버튼으로 환경 설정을 연다. 바꾼 값은 [적용]을 눌러야 이 PC에 저장된다.

게임 중에는 설정창에서 [게임 나가기]를 누르면 경고창이 뜨고, 나가면 패배로 저장한 뒤 로비로 간다.
대기실에서는 [방 나가기]를 누르면 나가기 확인창이 뜬다.

| 파일 | 하는 일 |
|---|---|
| `Scripts/UI/GameSettingsUI` | 게임 씬의 `UI_GameSettings`. ESC와 버튼으로 창을 여닫는다 |
| `Scripts/UI/LobbySettingsUI` | 로비의 `UI_Lobby_BtnSettings`와 대기실의 `UI_Room_BtnGameSettings`. ESC와 버튼으로 창을 여닫는다 |
| `Scripts/UI/RoomLeaveUI` | 대기실 설정창의 [방 나가기]를 누르면 설정창을 닫고 나가기 확인창을 연다 |
| `Scripts/UI/SettingsPopup` | 탭, 설정 항목, 적용, 되돌리기. `Prefabs/UI/SettingsPopup` 프리팹을 로비, 대기실, 게임이 같이 쓴다 |
| `Scripts/UI/UserSettings` | 설정을 PlayerPrefs에 저장하고 읽는다. 처음 값도 여기에 있다 |
| `Scripts/UI/GameLeavePopup` | 나가기 경고창. `Prefabs/UI/GameLeavePopup` 프리팹이다. 방장과 참가자의 설명이 다르다 |

## 설정 항목
| 항목 | 처음 값 | 지금 되는 것 |
|---|---|---|
| 마스터, 배경음, 효과음 볼륨 (0~100) | 80, 70, 85 | [사운드](sound.md)에 바로 적용 |
| 해상도, 화면 모드 | 모니터 크기, 전체 화면 | 적용하면 바로 바뀐다. 에디터에서는 바뀌지 않고 빌드에서만 바뀐다 |
| 마우스 감도 (0~100) | 50 | 저장만 |

- [적용]은 바뀐 값이 있을 때만 눌린다. 그냥 닫으면 바꾼 값을 버린다.
- 되돌리기는 화면의 값만 처음 값으로 바꾼다. 저장하려면 [적용]을 눌러야 한다.
- 해상도는 모니터보다 큰 것을 빼고 보여 준다.
- 로비와 대기실에서는 다른 팝업이 열려 있으면 ESC로 설정을 열지 않는다. 팝업을 새로 만들면 `UI_Lobby_BtnSettings`나 `UI_Room_BtnGameSettings`의 `Other Popups`에 추가한다.
- 대기실에서 설정창을 열어 둬도 준비와 시작은 그대로 진행된다. 게임이 시작되면 창은 대기실과 함께 사라진다.
- 대기실 이름에서 `UI_Room_PopupSettings`는 방 설정 변경 팝업이고, `UI_Room_PopupGameSettings`가 환경 설정이다.

```csharp
UserSettingsData settings = UserSettings.Load();  // 저장된 설정을 읽는 법
UserSettings.OnSaved += HandleSaved;             // [적용]을 눌러 저장했을 때
```

## 게임 중 동작
- 플레이와 연장 중에만 열린다. 카운트다운과 결과창에서는 톱니바퀴 버튼도 숨긴다.
- 게임이 끝나거나, 나가기 시작하거나, 접속이 끊기면 열린 창이 저절로 닫힌다.
- 창을 연 사람만 이동, 공격, 장전이 막힌다. 게임은 계속되므로 상대는 그대로 움직이고, 나를 맞힐 수도 있다.
- 조작은 `PlayerInputHandler`가 쓰는 입력 액션을 꺼서 막는다. 스킬이나 아이템 키가 생기면 `UI_GameSettings`의 `Blocked Actions`에 추가한다. 몸이 마우스 쪽으로 도는 것은 막지 않는다.
- 조준점이 마우스 화살표를 숨기므로, 창이 열린 동안에는 조준점을 끈다.

## 아직 없는 것
- 마우스 감도를 실제로 쓰는 것
- 로비의 [로그아웃]. 버튼은 `Interactable`을 꺼 두었다. 만들 때 켜고 `OnExitClicked`에 연결한다.

## 다른 화면에 붙일 때
```csharp
_settingsPopup.Open();
_settingsPopup.OnExitClicked += OpenLogoutPopup; // 왼쪽 아래 빨간 버튼
```
로비에서는 빨간 버튼의 글자(`BtnExit/Label`)를 「로그아웃」, 대기실에서는 「방 나가기」로 바꾸고, 게임 안내(`Notice`)를 끈다.
