---
owner: claude
status: review
branch: main
updated: 2026-12-14
---

# 폭풍 게이지 바 (게임 화면)

Game 씬에는 게이지 표시가 없었다(`GameFlowController.hudText`가 비어 있음). 폭풍 규칙일 때만 보이는 임시 막대를 추가한다. 아트가 아니라 단색 사각형이다.

## 내용

- `StormGaugeBar` (`Assets/Scripts/Gameplay/Presentation`): `GameplaySessionState.StormGauge`를 매 프레임 읽어 채움 비율을 그린다. 35 이하면 빨강, 35 위치에 흰 표시선. Storm이 아니면 숨김.
- 배경·채움·표시선은 `Awake`에서 생성한다. 씬에서 위치·크기와 세션 참조를 지정한다.
- `Game.unity`: `Ceil Canvas` 아래 `Storm Gauge Bar` (위쪽 가운데, y -24, 560 x 20 px, fileID 9400000001~3). 씬 YAML을 직접 고쳤다.
- `StormGauge.LowHealthThreshold` 읽기 전용 값 추가.

## Done

- 위 3개 변경. `e245596`에 커밋됨(push 전)

## Next

- 2026-12-14 12:07 마스터 PC: 이 변경이 들어간 작업 폴더에서 EditMode 635개 중 634 통과(실패 1개는 의도된 빈 채보). 컴파일은 확인됨.
- `Game.unity`에서 `sessionState` → `GameplaySessionState`(2200000004) → `Core System`(1721417048) 참조를 확인했다. Unity 씬 로드, 실제 위치·겹침과 최신 빌드는 미검증.
- 위치·크기·색은 임의값. Inspector에서 조절 가능
- 정식 아트와 연출(위험 구간 깜빡임 등)은 별도 작업
- `Ceil Canvas`는 Constant Pixel Size라 해상도에 따라 막대의 상대 크기가 달라진다

## Blockers

- 없음
