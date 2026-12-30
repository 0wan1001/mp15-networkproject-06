# 게임 화면 UI

## 목적
게임 중에 점수, 내 총알 수, 조준점, 피격 게이지, 기절 안내를 보여 준다. 화면 배치는 [화면 스케치](../Design/13-화면-스케치.md) 4장을 따른다.
값은 다른 스크립트에서 읽기만 한다. 점수는 [게임 화면 점수](match-score.md)에 따로 적는다.

## 구성
| 파일 | 하는 일 |
|---|---|
| `Assets/Scripts/UI/GameHudUI` | 내 캐릭터를 찾아 각 UI에 알려 주고, 전체를 켜고 끔 |
| `Assets/Scripts/UI/AmmoUI` | 총알 수 글자, 남은 총알 막대, 장전 진행 |
| `Assets/Scripts/UI/CrosshairUI` | 마우스 자리에 조준점 표시. 사거리 안은 흰색, 밖은 빨간색 |
| `Assets/Scripts/UI/HitGaugeUI` | 피격 게이지와 기절 안내 |
| `Assets/Scripts/UI/MatchScoreUI`, `PlayerScoreUI` | 플레이어 칸과 점수 막대 |
| `Assets/Prefabs/UI/GameHud.prefab` | 위 UI를 모은 프리팹. `Game` 씬에 놓여 있음 |

그림은 `Assets/ThirdParty/PaintUI`에서 가져온다.

## 흐름
| 언제 | 화면 |
|---|---|
| `Game` 씬이 열림 | 꺼 둔 채로 내 캐릭터가 생길 때까지 기다림 |
| 내 캐릭터가 생김 | 각 UI에 캐릭터를 알려 주고 켬. 윈도우 화살표를 숨김 |
| 결과를 받음 (`MatchResult.OnResultReceived`) | 전부 끄고 화살표를 다시 보여 줌 |

## 읽는 값
| UI | 값 |
|---|---|
| 총알 | `PlayerAttack`의 `Ammo`, `MaxAmmo`, `IsReloading`, `ReloadDuration` |
| 조준점 | `PlayerAttack.AttackRange`, `PlayerMovement.AimPoint`, `PlayerInputHandler.MousePosition` |
| 피격 게이지 | `PlayerHitState`의 `ShownGauge`, `IsStunned` |

## 지킬 것
- 게이지 그림은 `Gauge`가 아니라 `ShownGauge`로 고른다. `Gauge`는 기절 중에 계속 3이고, `ShownGauge`는 남은 시간에 맞춰 3에서 0까지 줄어든다.
- 게이지 그림은 0칸부터 순서대로 4장이다. `HitRule.asset`의 최대 칸 수를 바꾸면 그림도 맞춰 넣는다.
- 장전 막대는 내 화면에서 장전이 시작된 때부터 잰다. 실제 장전 완료는 호스트가 정한다.
- 새 UI는 `GameHud.prefab`의 `Content` 아래에 넣고, 내 캐릭터가 필요하면 `SetPlayer`를 만들어 `GameHudUI`에서 부른다.
- 씬에 놓은 `GameHud`에는 `_matchResult`를 연결한다. 비어 있으면 시작할 때 오류가 난다.

## 확인한 것
| 항목 | 혼자 | 두 창 접속 |
|---|---|---|
| 총알 수, 장전 막대, 조준점 색 | 됨 | 됨 |
| 게이지가 차고, 기절 중 1초에 한 칸씩 줄어듦 | 됨 | 됨 |
| 결과가 뜨면 UI가 꺼지고 화살표가 돌아옴 | 됨 | 됨 |
| 기절 안내의 지금 자리와 글자 | 됨 (1920x1080) | 안 해 봄 |

서로 다른 PC끼리 접속과 3명 이상은 확인하지 않았다. 게임 창이 세로로 길면 기절 안내 글자가 게이지와 겹친다.

## 아직 없는 것
- 스킬 쿨타임, 아이템 칸
- 내 얼굴과 닉네임 (게이지 위 빈 자리)
