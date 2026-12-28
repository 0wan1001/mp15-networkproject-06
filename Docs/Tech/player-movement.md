# 플레이어 이동과 카메라

## 목적
내 캐릭터를 바로 움직이고, 다른 PC에 위치와 방향을 보여 준다.
동기화 규칙은 [네트워크 동기화 명세](../Design/09-네트워크-동기화-명세.md)를 따른다.

## 구성
| 파일 (`Assets/Scripts/Game/Player/`) | 하는 일 |
|---|---|
| `CharacterData` | 캐릭터 수치 (지금은 이동 속도) |
| `PlayerInputHandler` | 내 키보드·마우스 입력 받기. 다른 스크립트는 읽기만 함 |
| `PlayerMovement` | 이동, 마우스 쪽 보기 |
| `TopDownCamera` | 내 캐릭터 따라가기 |

## 흐름
입력 → `PlayerMovement`가 `CharacterController`로 이동 → `NetworkTransform`(소유자 권한)이 다른 PC에 전송

## 지킬 것
- 남의 캐릭터는 `CharacterController`를 끈다. 그래서 플레이어끼리 서로 통과한다.
- 피격 판정용 콜라이더는 따로 붙여야 한다.
- 새 키는 `PlayerInputHandler`에 추가한다.

## 쓰는 방법
- `NetworkManager`의 Player Prefab에 `Assets/Prefabs/Player/Player.prefab`을 넣는다.
- 메인 카메라에 `TopDownCamera`를 붙인다. 없으면 캐릭터가 생길 때 오류가 난다.

## 아직 없는 것
담 넘기, 둔화, 기절, 시작 위치, 캐릭터 모델
