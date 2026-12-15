---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# PathCameraRuntimeTests가 됐다 안 됐다 하는 원인

`PathCameraRuntimeTests.CameraTwoClickEndDragUndoAndActualPreviewMatchGame`이 "Seeking should keep the same ribbons"에서 가끔 실패했다. 원인은 테스트가 실제 오디오 시계에 걸려 있던 것이고, 제품 코드는 고치지 않았다.

## 원인

- 테스트는 `clock.StartTestPlay(0d)` 뒤에 `SetTestMs`로 시간을 직접 옮기며 리본이 그대로인지 본다.
- `ChartCore`는 음악 시작을 `dspTime + schedulingLeadTimeSeconds`(기본 0.2초)로 예약한다. `ChartTestPlay.ApplyTimelinePosition`은 `HasReachedScheduledStart`가 참이 된 뒤에만 자동 연주 프레임을 처리한다.
- 테스트가 0.2초 안에 끝나면 자동 연주가 돌지 않아 통과한다. PC가 느려 0.2초를 넘기면 자동 연주가 Knob 노트를 처리해 리본을 숨기고(`hideProcessedNotes`), 리본 목록이 달라져 실패한다.
- 재현: `StartTestPlay` 뒤에 600ms 대기를 넣으면 항상 실패했다(2026-12-15, batchmode).

## Done

- `Assets/Tests/EditMode/ChartMaker/PathCameraRuntimeTests.cs`: 테스트용 `ChartCore`의 `schedulingLeadTimeSeconds`를 3600초로 둔다. 이 테스트는 예약 시작 전 화면을 보는 것이므로 시작 시각이 테스트 중에 오지 않게 했다. 단언은 그대로다.

## 검증

- 600ms 대기를 넣은 채로 수정 전 실패(3개 중 1 실패), 수정 후 통과(3/3). 대기는 뺐다.

## Next

- `ManualTestPlaySmoke.cs`도 `StartTestPlay`를 쓴다. 같은 문제가 있는지는 보지 않았다.

## Blockers

- 없음. 미커밋.

## 바뀐 파일

- `Assets/Tests/EditMode/ChartMaker/PathCameraRuntimeTests.cs`
- `handoff/path-camera-test-flaky.md`, `handoff/work-log.md`(한 줄)
