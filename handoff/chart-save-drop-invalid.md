---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# 규칙에 안 맞는 부분만 빼고 채보 저장

ChartMaker 저장이 규칙 위반 하나 때문에 통째로 거부되던 것을, 걸린 요소만 빼고 저장하도록 바꾼다(마스터 요청 12-15). 뺀 것은 화면에 목록으로 보여 준다.

## Done

- `Assets/Scripts/ChartMaker/Builder/ChartSaveSanitizer.cs` (새 파일)
  - 저장 규칙을 다시 구현하지 않는다. 실제 저장 검증(`ChartFileCodec.Serialize` + `Parse`)을 그대로 불러, 어느 요소를 빼면 통과하는지만 좁힌다.
  - 뺄 수 있는 요소: Effect, Camera, Knob 점(첫째·둘째), 예전 Floor 단타, 예전 Long Floor(Start와 End는 한 묶음).
  - 빼지 않는 것: 레인 노트, BPM, Line Speed, 마커, 곡 정보(레벨·제작자·파일명·musicId). 이쪽이 원인이면 지금처럼 저장을 거부한다.
  - 두 요소가 서로 부딪치면 뒤에 있는 쪽을 뺀다(예: 겹치는 Camera 범위).
  - 빼서 빈 줄이 된 위치는 파일과 편집 화면 양쪽에서 없앤다.
- `Assets/Scripts/ChartMaker/Builder/ChartToFile.cs`
  - 저장 순서: 뺀 복사본으로 파일을 쓰고, 파일 쓰기가 끝난 뒤에만 편집 중인 채보에서 같은 요소를 뺀다. 저장이 실패하면 채보는 그대로다.
  - 빼는 것과 미완성 롱노트 변환(기존 기능)을 Undo 한 번으로 되돌릴 수 있다.
  - `LastSaveNotices`: 마지막 저장이 빼거나 바꾼 것의 목록(마디, 위치, 종류, 이유). 미완성 롱노트 변환도 여기에 들어간다. 전에는 Console 경고뿐이었다.
- `Assets/Scripts/ChartMaker/UI/ChartMakerTopMenuController.cs`
  - 목록이 있으면 상태 줄에 "Saved with N change(s)"를 띄우고 "Saved with changes" 창에 전부 보여 준다. 창은 코드로 만들며 UXML은 바꾸지 않았다.
  - "저장하고 새로 만들기/열기/종료"에서 빠진 것이 있으면 저장만 하고 멈춘다. 이유: 목록을 못 보고 창이 닫히면 Undo도 못 한다.
- 직전 판은 기존 동작대로 `.rd.bak`에 남는다(`ChartEffectFileStore.Save`, 변경 없음).
- `Assets/Tests/EditMode/ChartMaker/ChartSaveSanitizerTests.cs`: 7개.
- `Assets/Docs/MIGRATION.md`: Floor 쌍 "거부" 설명에 저장 동작 한 줄 추가.

## 검증 (2026-12-15 12:20경, 마스터 PC batchmode)

- EditMode 681개 중 680 통과. 실패 1개는 의도된 빈 채보. 새 테스트 7개 모두 통과.

## Next

- 검증 완료(12-15 마스터 실플레이): ChartMaker에서 규칙에 안 맞는 것을 넣고 저장하면 "Saved with changes" 창이 뜨고 Undo로 복구된다.
- 미검증: `ChartToFile.SaveToPath` 전체 경로는 자동 테스트가 없다(빼는 계획과 편집 채보 적용만 테스트).
- 저장은 통과해도 Test Play나 rmp 내보내기에서만 걸리는 규칙(Knob 경로 겹침, 노트 충돌 등)은 그대로 남는다. 저장 단계에서 검사하지 않기 때문이다.
- 위반이 수백 개면 저장이 몇 초 걸릴 수 있다(요소 하나에 검증 약 10회).

## Blockers

- 없음. 마스터 지시로 커밋, push 안 함.
