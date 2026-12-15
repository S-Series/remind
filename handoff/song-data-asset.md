---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# 곡 데이터를 ScriptableObject로 전환

곡 폴더의 `data.json`을 없애고 곡마다 `SongData` 에셋을 원본으로 둔다. ChartMaker는 `.rd`만 본다.

## 마스터 결정 (2026-12-15)

- 곡 공통 정보는 SO가 원본. `data.json`은 사본도 남기지 않는다.
- ChartMaker는 작업 중인 `.rd`만 의존한다. 곡 데이터 검사, 곡 폴더 음원 찾기, 음량 배수를 뺀다.
  게임에 넣는 정리는 작업자가 폴더로 옮기면서 한다.
- 카탈로그 갱신 전에 SO가 폴더의 `.rd`를 보고 난이도 목록을 갱신한다.
- 레벨은 SO에서 두 방식으로 입력: 숫자(정수 1~20, 소수 0~9 드롭다운) 또는 문자열.
- `.rd` 헤더 값을 Inspector에서 고친다. BPM과 시작 보정도 연다(경고 문구 포함).

## Done

- `SongDataAsset`(Gameplay/Demo) + `SongContentCodec.Create(SongContentDraft)`: JSON 없이 같은 검증으로 `SongContent`를 만든다.
- `MusicCatalogEntry.songData`가 `SongDataAsset`이 됐고, Game 쪽 읽기(AppRoot, GameplayChartSessionController,
  MusicTrackRow, ReMindRecordsController, ResultScenePresenter, 스모크, 기준선 검사)는 `ToContent()`를 쓴다.
- `MusicCatalogBuilder`: 폴더 바로 아래의 SongData 하나를 찾고, `.rd`를 읽어 SO의 `charts`를 갱신한 뒤 카탈로그를 쓴다.
  레벨은 SO가 이긴다. `.rd`가 처음 보일 때만 `.rd`의 `level`이 초기값이 된다. 제작자·Extra 이름·BPM은 `.rd`가 이긴다.
- 레벨 표시: `MusicDifficultyEntry.LevelText`(예 "12.7"). `Level`(int)은 정렬·필터용 정수 자리(문자열 레벨은 0).
  곡 선택, 곡 소개, 결과, ReMind 기록이 `LevelText`를 쓴다. `SongChartInfoDrawer`가 드롭다운을 그린다.
- ChartMaker: `SongContentFileStore` 삭제, `ChartToFile`/`FileToChart`의 곡 데이터 호출 삭제.
  음원은 마지막에 쓴 파일 복원, 없으면 선택 창(기존 동작).
- `MusicFolderCreator`가 `data.json` 대신 `<musicId>.asset`을 만든다. `MusicDataAssetCreator`, `MusicDataTemplate.json` 삭제
  (SO의 CreateAssetMenu와 Tooltip이 대신한다).
- `REmindChartAssetImporterEditor`: `.rd` 헤더 6개 값을 고쳐 `ChartEffectFileStore.Save`로 저장(검증, `.rd.bak`). 노트 줄은 그대로.
- 기존 5곡을 일회용 변환 메뉴로 옮겼다(값 일치 검사 포함). 변환 뒤 `data.json` 5개와 변환 메뉴를 지웠다.
- 테스트: `ChartMakerFileOpenTests`의 곡 음량 복원 부분은 없어진 기능이라 뺐고 이름을 `ManualChartOpenKeepsCurrentAudio`로 바꿨다.
  `ResultScenePresenterTests`, `PlayRecordListTests`는 타입 변경에 맞췄다.
- 검증(batch): 변환 5곡 성공, EditMode 698/699(의도된 빈 채보 1개만 실패), 스모크 `GAME_PLAYMODE_SMOKE_PASSED`.

## Next

- 미검증: SongData Inspector(레벨 드롭다운, 여러 개 동시 수정), `.rd` Inspector 저장, Music Folder 창으로 새 곡 만들기,
  ChartMaker 열기·저장, 화면의 레벨 표시("12.0" 형식). 전부 눈으로 본 적 없다.
- `SongContentCodec.Parse`(JSON)와 `SongContent.AudioFile/JacketFile`은 이제 테스트만 쓴다. 정리 후보.
- 정렬·필터가 소수 자리를 보지 않는다. 필요하면 `Level`을 10배 정수로 바꾸는 것을 검토.
- 커밋은 마스터가 나중에 한 번에 한다.

## Blockers

- 없음

## 바뀐 파일

- 새 파일: `Assets/Scripts/Gameplay/Demo/SongDataAsset.cs`, `Assets/Editor/SongChartInfoDrawer.cs`,
  `Assets/Editor/REmindChartAssetImporterEditor.cs`, `Assets/Data/Music/*/<musicId>.asset` 5개(각 .meta)
- 삭제: `Assets/Data/Music/*/data.json` 5개, `Assets/Scripts/ChartMaker/Builder/SongContentFileStore.cs`,
  `Assets/Editor/MusicDataAssetCreator.cs`, `Assets/Editor/MusicDataTemplate.json`(각 .meta)
- 수정: `SongContent.cs`, `MusicCatalog.cs`, `MusicTrackRow.cs`, `MusicSelectController.cs`, `AppRoot.cs`,
  `GameplayChartSessionController.cs`, `ReMindRecordsController.cs`, `ResultScenePresenter.cs`, `SongIntroInfo.cs`,
  `SongIntroOverlay.cs`, `PlayRecordList.cs`, `ChartToFile.cs`, `FileToChart.cs`, `MusicCatalogBuilder.cs`,
  `MusicFolderCreator.cs`, `PlayableGameSceneBuilder.cs`, `RuntimePackageAssetBuilder.cs`, `PlayableGameSmokeRunner.cs`,
  `REmindBaselineChecks.cs`, `MusicCatalog.asset`, 테스트 3개, 문서(MusicContent, ARCHITECTURE, GameOverview,
  GameplayStructure, Inventory, ChartFormat)
- 다른 작업과 겹치는 파일: `AppRoot.cs`, `MusicSelectController.cs`, `ResultScenePresenter.cs`, `ReMindRecordsController.cs`,
  `PlayRecordList.cs`, `MusicCatalogBuilder.cs`, `MusicCatalog.asset`(마스터의 super_ambulance 변경 포함)
