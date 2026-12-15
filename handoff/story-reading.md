---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# 스토리 읽기 골격

Arcaea식. 곡은 처음부터 열려 있고, 지정 곡을 클리어하면 이야기 항목이 열린다. 목록·본문 화면, 가림 3단계, 읽음 저장, 결과 화면 알림.

## Done

- 규칙: `StoryEntry.cs`(StoryEntry, StoryRow, StoryList), `StoryCatalog.cs`(ScriptableObject, 규칙은 All/Any 한 줄 목록).
- 저장: 저장 버전 8, `readStoryIds`, `IsStoryRead`, `MarkStoryRead`(저장 실패 시 안 읽음 유지).
- 화면: `StoryOverlayController` + `Assets/Prefabs/UI/StoryOverlay.prefab`(Bootstrap, AppRoot 연결). 마지막 쪽 "읽기 완료"에서 읽음 저장, Esc로 나가면 안 읽음.
- 가림: NotHidden은 제목+조건, Masked는 "？？？", Puzzle은 "？？？"+힌트, Invisible은 열리기 전 목록에 없음.
- Home: Story 버튼이 목록을 열고, 안 읽은 수를 "새 이야기 N"으로 표시.
- Result: 이번 결과로 열린 항목이 있으면 `NEW_STORY_Button`(MUSIC SELECT 위, 임시 위치) 표시. 1개면 본문으로 바로.
- 빌더: `StoryOverlayPrefabBuilder`(메뉴 ReMind/Build Story Overlay). batch 실행 성공.
- 샘플: `Assets/Data/Story/StoryCatalog.asset`의 `sample-*` 5개는 화면 확인용 임시 글. 기획 아님.

## Next

- 마스터 눈 확인: Home의 Story, 결과 화면의 새 이야기 버튼, 배치.
- 실제 이야기 글과 항목별 조건은 마스터가 정한다. `Assets/Docs/WorldSetting.md`에는 세계관만 있고 편별 글은 없어 샘플을 그대로 뒀다.
- 미구현: 힌트 여닫기, 재방문 시 마지막 선택 복원.

## Blockers / 미검증

- EditMode 694개 중 693 통과(의도된 빈 채보 1개만 실패). 스모크 `GAME_PLAYMODE_SMOKE_PASSED`(Home 테스트 수정 전 실행).
- `HomeMenuActionsTests`의 Story 테스트는 새 동작 기준으로 바꿨다(AppRoot가 없으면 오류를 남기고 Home 조작은 유지).
- 실제 화면 모양, 키보드 이동은 눈으로 미검증. 미커밋.

## 바뀐 파일

- 새 파일: `Assets/Scripts/Gameplay/Story/StoryEntry.cs`, `StoryCatalog.cs`, `Assets/Scripts/Gameplay/Demo/StoryOverlayController.cs`, `Assets/Editor/StoryOverlayPrefabBuilder.cs`, `Assets/Prefabs/UI/StoryOverlay.prefab`, `Assets/Data/Story/StoryCatalog.asset`, `Assets/Tests/EditMode/Gameplay/StoryListTests.cs`, `StoryOverlayTests.cs` (각 .meta, `Assets/Data/Story.meta`)
- 수정: `AppRoot.cs`, `LocalPlayerDataStore.cs`, `HomeMenuActions.cs`, `ResultMenuActions.cs`, `ResultScenePresenter.cs`, `Assets/Editor/MenuNavigationSceneBinder.cs`, `Bootstrap.unity`, `Result.unity`, `LocalPlayerDataStoreTests.cs`, `ItemInventoryTests.cs`(버전 문자열 7→8), `HomeMenuActionsTests.cs`, `Assets/Docs/ScreenFlow.md`, `GameIA.md`, `ARCHITECTURE.md`
- AppRoot, ResultScenePresenter, Bootstrap, Result는 [정식 UI 작업](formal-play-ui.md)과 같은 파일이라 커밋을 나눌 때 hunk 단위로 갈라야 한다.
