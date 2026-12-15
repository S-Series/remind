---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# 종료 확인 창·빠른 재시작 표시를 프리팹으로, 랭크 이미지 적용

코드로 만들던 임시 UI 둘을 프리팹으로 옮기고, 보류했던 랭크 이미지 13개를 곡 선택과 결과 화면에 연결했다. 배치와 색은 예전 임시 모양 그대로이고, 이제 프리팹에서 고칠 수 있다.

## Done

- 종료 확인 창: `Assets/Prefabs/UI/ExitConfirmPopup.prefab`. 인스턴스는 `Bootstrap.unity`의 설정 팝업 옆(같은 캔버스)에 두고 `AppRoot.exitConfirm`에 연결했다. 설정·캐릭터 창과 같은 방식이다.
  - `ExitConfirmPopup`은 프리팹의 참조(scope, 취소·종료 버튼)만 쓴다. 코드로 창을 만들던 `Create`는 지웠다(이유: 프리팹으로 대체).
  - `HomeMenuActions.ExitGame`은 `AppRoot.TryOpenExitConfirm`을 부른다. 전환 중이거나 설정·캐릭터 창이 열려 있으면 열지 않는다. **`Home.unity`는 건드리지 않았다**(마스터 미커밋 변경과 섞이지 않게).
- 빠른 재시작 표시: `Assets/Prefabs/UI/QuickRestartIndicator.prefab`(글자 RESTART와 채워지는 막대). `Game.unity`의 `GameFlowCanvas`에 두고 `GameFlowController.quickRestartIndicator`에 연결했다. 누르는 동안만 보인다.
  - HUD 글자에 `Restart 60%`를 붙이던 코드는 지웠다. **`Game.unity`의 `hudText`는 연결돼 있지 않아서(fileID 0) 그 임시 표시는 실제로는 보인 적이 없다.**
- 랭크 이미지: `MusicSelectController`와 `ResultScenePresenter`에 테두리용 `Image`와 `rankBorderSprites`를 추가했다. 두 씬에 `Rank Border`(랭크 글자와 같은 자리, 바로 뒤)를 만들고 글자·테두리 배열을 `RankGrade` 순서 11칸으로 채웠다.
  - 새로 보이는 것: A+, AA, AA+, S+ 글자와 D~S+ 9개 랭크의 테두리.
  - **SS, SS+는 그림이 없어 비워 뒀다.** 결과 화면은 랭크 글자(`rankValue`)가 연결돼 있지 않아 **SS, SS+를 받으면 결과 화면에 랭크가 아무것도 안 보인다**(이번 변경 전부터 같다). 그림이 오면 `PlayUiPrefabBuilder.RankFileNames`의 두 칸을 채우고 다시 돌린다.
- `Assets/Editor/PlayUiPrefabBuilder.cs`(메뉴 `ReMind/Build Play UI Prefabs`): 위 프리팹 2개 생성, Bootstrap·Game 배치, 두 씬의 랭크 연결을 한다. 다시 돌리면 프리팹은 새로 만들어지고(**프리팹을 손으로 고친 뒤에는 돌리지 않는다**) 씬의 기존 인스턴스는 유지한다.
- `ResultSceneDataBinder`: 랭크 배열을 5칸으로 되돌리지 않게 같은 채우기 함수를 쓴다.
- 테스트: `ExitConfirmPopupTests`는 프리팹을 불러와 같은 내용을 검사한다(단언 그대로).

## 검증

- batchmode로 빌더 실행 성공(`PLAY_UI_PREFABS_BUILT`). 씬 4개 diff는 추가만 있다(Bootstrap +115, Game +119, MusicSelect +95, Result +95).
- EditMode 전체와 플레이 스모크 결과는 work-log 줄 참조.
- 미검증: 실제 화면. 종료 창 모양, 재시작 막대 위치(화면 위 가운데, 위에서 140), 랭크 테두리와 글자의 겹침·크기.

## Next

- 마스터: 화면 확인 후 프리팹과 `Rank Border` 위치 조정.
- SS, SS+ 랭크 그림.

## Blockers

- 없음. 미커밋.

## 바뀐 파일

- 새 파일: `Assets/Prefabs/UI/ExitConfirmPopup.prefab`, `Assets/Prefabs/UI/QuickRestartIndicator.prefab`, `Assets/Scripts/Gameplay/Presentation/QuickRestartIndicator.cs`, `Assets/Editor/PlayUiPrefabBuilder.cs` (각 `.meta` 포함)
- 코드: `Assets/Scripts/Gameplay/AppRoot.cs`, `Assets/Scripts/Gameplay/Demo/ExitConfirmPopup.cs`, `HomeMenuActions.cs`, `GameFlowController.cs`, `MusicSelectController.cs`, `ResultScenePresenter.cs`, `Assets/Editor/ResultSceneDataBinder.cs`
- 씬: `Assets/Scenes/Bootstrap.unity`, `Game.unity`, `MusicSelect.unity`, `Result.unity`
- 테스트: `Assets/Tests/EditMode/Gameplay/ExitConfirmPopupTests.cs`
- 문서: `handoff/formal-play-ui.md`, `handoff/menu-shortcuts.md`(한 줄), `handoff/work-log.md`(한 줄)
