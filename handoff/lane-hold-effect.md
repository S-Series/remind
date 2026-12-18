---
owner: claude
status: review
branch: main
updated: 2026-12-18
---

# 레인 키 홀드 임시 이펙트

레인 키를 누르고 있는 동안 그 레인에 빛줄기를 보여 준다. 노트가 없어도 나온다. 롱노트 전용 이펙트는 만들지 않는다(2026-12-17 마스터 지시).

## Done

- `LaneHoldEffect`(Assets/Scripts/Gameplay/Presentation)를 추가하고 Game 씬의 Core System에 붙였다. `RhythmInputRouter.IsLanePressed`로 키 상태를 읽어 판정선 위치에 빛줄기를 그린다.
- 빛줄기는 6개다. 메인 4열은 지상 키와 에어 키가 같은 열을 켠다. 좌우 지상 레인(8, 9)은 두 열 너비다. 중앙(Space)은 없다.
- Inspector 값(모두 임시): 색 흰색 알파 0.35, 너비 레인의 0.9, 길이 40, 바닥 위 높이 0.05, 켜짐 0.03초, 꺼짐 0.12초, sortingOrder 0, 스프라이트(비우면 위로 옅어지는 흰 띠를 만든다).
- Knob 경로로 라인이 옆으로 움직이면 빛줄기도 같이 움직인다(`DemoPlayController.JudgementLineOffset`, `PlayableChartView.LineOffsetAt`).
- 롱노트 밝기는 코드를 바꾸지 않았다. 이미 판정 중에는 밝기 100%로 판정선에서 잘리고, 놓치면 40%로 어두워진다([long-note-clip](long-note-clip.md)).
- Auto Play는 키 입력이 없어 빛줄기가 나오지 않는다.
- ChartMaker Test Play에는 넣지 않았다. 그쪽은 `RhythmInputRouter`를 쓰지 않아 따로 연결해야 한다.
- 선별 EditMode 86개 중 85 통과(Logs/EffectBaselineResults/20261217-161511-lanehold). 실패 1개는 기존의 의도된 `EffectBaselineTests.Acceptance("GameScene_WiresFullSongAndFlow")`다.

- 2026-12-18 마스터 실화면 확인: 빛줄기는 나오지만 레인보다 아래에 그려져 플레이 중 안 보였다. 원인은 레인 캔버스(Play Canvas)가 Default 레이어 order 2인데 빛줄기가 order 0이었던 것. 기본값과 Game 씬 값을 3으로 올렸다(노트는 그 위의 Notes 레이어). 미커밋. 마스터의 Unity가 열려 있어 batch 테스트를 못 돌렸다. **`LaneHoldEffectTests` 미실행, 실화면 재확인 필요.**

- 2026-12-18 마스터 결정 "위로 세우자": 빛줄기를 바닥에 눕히지 않고 판정선에 세운다(바닥에 수직). Knob 경로로 레인이 휘어도 어긋나지 않게 하려는 것이다. `height` 값은 없앴고 `length`는 기둥 높이가 됐다(임시 20). 미커밋, Unity가 열려 있어 테스트 미실행.
- 2026-12-18 마스터 결정: 판정이 처리되면 그 레인에서 판정 색 빛줄기를 위로 강하게 띄우고 ease-out으로 사라지게 한다. `LaneHoldEffect`가 `NoteJudgementSystem.NoteJudged`를 받는다. 임시값은 P+ 하늘색, P 노랑, Great 초록, Miss 빨강(알파 0.9), 높이 20에서 45로, 0.25초. 모두 Inspector에서 바꾼다.
  - 띄우지 않는 것: 롱노트 틱, 놓쳐서 난 자동 Miss(마스터 지시), Auto Play, 중앙 레인. 키를 누르지 않은 레인도 판정되면 띄운다. 잘못 눌러서 난 Miss는 빨강으로 띄운다.
  - 미커밋, Unity가 열려 있어 테스트 미실행.
- 2026-12-18 커밋: 정렬 순서·세로 기둥·판정 색 버스트를 로컬 main에 328d49b로 커밋했다(push 안 함). 커밋 전 `LaneHoldEffectTests` 3개 통과(Logs/EffectBaselineResults/20261218-lanehold-commit2). 첫 실행에서 기둥 두께 검증 1개가 틀려(스프라이트 bounds 두께 0.2) 테스트만 고쳤다. 실화면·전체 EditMode 미검증.

## Next

- 로컬 main에 커밋했다(0c4a8bf, push 안 함).
- **미검증:** 실제 화면. 빛줄기가 노트·바닥과 겹치는 순서(sortingOrder), 색, 길이, 위치를 마스터가 보고 조정해야 한다.
- 전체 EditMode와 빌드는 돌리지 않았다.

## Blockers

- 없음
