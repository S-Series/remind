---
owner: claude
status: done
branch: main
updated: 2026-12-10
---

# 롱노트 판정선 처리 + 다시 잡기

롱노트가 누르는 중에도, 놓친 뒤에도 판정선 아래로 그대로 빠지던 것을 고친다. 누르는 중에는 판정선에서 잘리고, 놓치면 어둡게 지나가며, 다시 누르면 다시 잡힌다.

## Done

- 판정 구조 확인: 지점(Start/Mid/End) 사이 구간마다 결과 1개. Hold는 Start/End 2지점(결과 1개), LongScratch(Floor Long 포함)는 Mid 여러 개. 중간 틱은 없음. Air는 롱이 없고, 이전 CenterHold는 컴파일 때 왼쪽 LongScratch로 바뀐다.
- 다시 잡기(`PlayableJudgementSession`): 구간을 놓쳤거나 중간에 뗐어도, 그 구간의 다음 지점 전에 다시 누르면 잡힌다(몸통이 다시 밝아지고 판정선에서 잘린다). 다시 잡은 그 구간의 결과는 Miss(`RecoveredGrade`)이고, Mid를 잡은 채 지나가면 이후 구간은 원래대로 판정한다. Hold는 구간이 하나라 다시 잡아도 결과는 Miss다.
  - 2026-12-09 마스터 결정: "롱노트 판정을 통으로 하나로 할 게 아니어서 일단은 Miss". 나중에 롱노트를 구간/틱 단위로 판정하게 바꿀 계획이며, 그때 다시 잡은 뒤 남은 부분이 점수를 받게 된다. `RecoveredGrade`는 그때까지의 임시 값이다.
  - 다른 노트가 받을 수 있는 press는 가져가지 않는다(롱 안쪽 같은 레인 단타, End 시각 이후의 다음 노트).
  - Mid 창(±100ms) 안의 press는 기존 규칙 그대로 "다음 구간 합류"이고 현재 구간은 Miss.
- 표시 상태 `LongNoteHoldState`(Waiting / Holding / Dropped)를 세션이 계산한다. Auto Play는 Start 시각부터 Holding.
- 표시(`PlayableChartView.UpdateLongBodies`): Holding이면 몸통 아래쪽을 판정선에서 자른다. 그 외에는 선 아래 6 월드 유닛(`DroppedTailLength`)까지만 그린다. Dropped는 밝기 40%(`DroppedBrightness`).
- 연결: Game(`DemoPlayController.Update`), ChartMaker Manual Test Play(`ManualTestPlayScene.LateUpdate`).
- 테스트: `PlayableJudgementSessionTests`에 7개, `LongBodyClipTests` 2개 추가.
- EditMode: 603 중 602 통과. 실패 1은 기존 의도된 `EffectBaselineTests.Acceptance("GameScene_WiresFullSongAndFlow")`.
- 커밋 제외: Unity가 건드린 폰트 에셋 2개, `MusicCatalog.asset`, `ProjectSettings/*`, `.vscode/settings.json`, `long-note-clip.slnx`.

## Next

- 2026-12-10 마스터 실플레이로 정상 확인. main에 병합됨. 아래 세부 항목은 따로 지적받지 않았다.
- 실제 화면 세부: 판정선 위치와 잘리는 위치가 맞는지, 40% 밝기, 선 아래 6유닛 길이, Knob 경로로 휜 롱의 잘린 모양.
- 누르는 중 이펙트는 넣지 않았다. 기존 레인 히트 애니메이션을 반복 재생하는 방법이 있지만 모양을 보고 정해야 한다.
- 박스 몸통(`Long_IG`, `FloorLong_IG`)만 처리한다. NoteLength가 없는 대체 프리팹 경로는 그대로다.
- 누르는 동안 매 프레임 리본 메쉬와 콜라이더를 다시 만든다. 동시에 잡는 롱이 많을 때 부하 미측정.

## Blockers

- 없음
