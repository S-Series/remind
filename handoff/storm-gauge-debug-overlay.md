---
owner: claude
status: done
branch: main
updated: 2026-12-10
---

# 폭풍 게이지 디버그 오버레이

폭풍 게이지 수치를 플레이 중에 화면으로 보는 개발용 표시. 게임 HUD가 아니다. 튜닝용.

## 표시 내용 (화면 왼쪽 위)

- Value: 현재 값 / 최대. 35 이하면 `LOW` (Miss 기본값이 -5로 바뀌는 구간)
- Drain/s: 길이 보정 후 초당 감소량과 길이 배율
- Note scale: 노트 배율
- Last: 마지막 판정, 실제로 바뀐 양(모디파이어 적용, 0~최대에서 잘린 뒤), Miss면 그때 쓴 관성 배율
- Miss mult: 지금 Miss가 나면 곱해질 관성 배율 (시간이 지나면 1로 내려감)

## 켜고 끄기

- 에디터와 Development Build에서만 `GameplaySessionState.Awake`가 자동으로 붙인다 (`Debug.isDebugBuild`). 릴리스 빌드에는 없다.
- `F3`으로 숨김/표시. 규칙이 Storm이 아니면 아무것도 그리지 않는다.

## Done

- `StormGauge`: 읽기 전용 값 추가 (`DrainPerSecond`, `IsLowHealth`, `MissMultiplierAt`, `CurrentMissMultiplier`, `LastJudgement`, `LastMissMultiplier`, `LastAppliedDelta`). 계산 결과는 그대로다.
- `StormGaugeDebugOverlay` (IMGUI, 씬 수정 없음)
- `GameplaySessionState.Awake`: 플레이 중 디버그 빌드에서만 오버레이 추가
- `StormGaugeTests.ReadoutsReportScaledDrainAndLastJudgement` 1개 추가

## Next

- 2026-12-10 마스터 실플레이로 화면 표시 확인. EditMode 전체는 이 변경 뒤 미실행.
- 실제 게임 HUD용 폭풍 게이지 바는 별도 작업

## Blockers

- 없음
