---
owner: claude
status: review
branch: main
updated: 2026-12-17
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

## Next

- 로컬 main에 커밋했다(0c4a8bf, push 안 함).
- **미검증:** 실제 화면. 빛줄기가 노트·바닥과 겹치는 순서(sortingOrder), 색, 길이, 위치를 마스터가 보고 조정해야 한다.
- 전체 EditMode와 빌드는 돌리지 않았다.

## Blockers

- 없음
