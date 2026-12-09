---
owner: claude        # claude | codex | gemini | human
status: review       # todo | in-progress | blocked | review | done
branch: agent/claude-w9-find-cleanup
updated: 2026-12-09
---

# W9 레거시·전역 상태 정리 (Find 계열 호출)

런타임 코드(Assets/Editor, Tests 제외)의 `Find` 계열 호출 27개를 Inspector 참조, 기존 소유자의 명시적 초기화로 바꾼다. Test.cs, DemoPlay fixture, Gameplay/Demo 네임스페이스는 건드리지 않는다.

## Done

- Step 1 Gameplay (3개): `TempLoader`의 `GameObject.Find("NoteField")`, `HitSoundPlayer`·`JudgeEffectPool`의 `NoteJudgementSystem` 검색 제거. Game/DemoPlay 씬에서 모두 Inspector로 연결돼 있음을 확인.
- Step 2 ChartCore 조회 (6개): `ChartToFile`, `FileToChart`, `ChartPlacementController`, `ChartBpmDisplay`, `ChartDataPopup`의 `Find` 대체 경로 제거, 기존 `ChartCore.Instance`(MonoSingleton)만 남김. 상단 메뉴의 ChartCore 검색은 Step 3에서 제거.
- Step 3 상단 메뉴 (7개): `ChartMakerTopMenuController.ResolveDependencies`의 검색 제거. 7개 모두 씬에서 연결돼 있고 `ChartMakerSceneFlowTests`가 검사한다. 메뉴가 소유자로서 `ChartToFile.SetPlacementController`, `ChartNoteEditPopupController.Initialize(..., fileToChart)`, `ChartMakerInputRouter.SetTextInputRoot`를 호출한다.
- Step 4 파일 IO (3개): `ChartToFile`·`FileToChart`의 `ChartPlacementController` 검색, 노트 편집 팝업의 `FileToChart` 검색 제거(위 초기화로 대체).
- Step 5 편집 뷰 (6개): `ChartAction.chartScroll`, `ChartScroll.previewFloorRenderer`, `ChartTestPlay.chartScroll/laneHitEffectPlayer` 검색 제거(씬 연결됨). `ChartScroll.guideGenerate`는 `GuideGenerate.Instance` 다음 같은 오브젝트의 `GetComponent`, `ChartTestPlay.previewFloorRenderer`는 `chartScroll.PreviewFloorRenderer`, `selectionController`는 `placementController.GetComponent`로.
- Step 6 팝업 (1개): `ChartDataPopup.topMenuController`를 `ChartMaker.unity`에서 직접 연결(1줄, 소유자가 없어 Inspector 연결).
- Step 7 입력 (1개): `ChartMakerInputRouter`의 `FindObjectsByType<UIDocument>`를 상단 메뉴가 등록한 루트 하나로 대체. ChartMaker의 UIDocument는 상단 메뉴 하나뿐이다.
- 런타임 `Find` 계열 호출 0개.

## Next

- Unity Editor에서 ChartMaker 수동 확인(미검증): Chart Data 팝업의 Open Chart/Open Music 버튼, 노트 편집 창 Effect "Reload JSON", 상단 메뉴 TextField 입력 중 단축키 차단, 미완 Long 노트가 있는 채보 저장 후 뷰 갱신, In-Game Test Play 바닥·선택 포커스.
- Game 씬 Play: 판정 이펙트와 히트음.
- 남은 static 상태(이번 범위 밖): `ChartManager`, `ChartEditHistory`, `ChartEffectDocumentState`, `GuideGenerate.Instance/ReferenceY`, `ChartScroll.PreviewCamera*`, `ChartPlacementController.UseYClamp/YGuideCount/SnapKnobX`, `MonoSingleton<T>.Instance`(ChartCore), `PopupContext.OpenPopupCount`, `AppRoot.Current`.
- ROADMAP/TASKS의 W9 행 갱신은 마스터 판단.

## Blockers

- 없음
