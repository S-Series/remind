---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# ReMind 메뉴 3탭 (개요·곡별 기록·수집)

`Assets/Docs/ScreenFlow.md` 7절의 첫 범위를 조회 전용으로 만들었다. 저장 형식은 바꾸지 않았다.

## Done

- 규칙: `PlayRecordList`(순수 C#). 공개되지 않은 곡(가려진 히든곡)과 잠긴 난이도는 행·합계·총수에서 모두 뺀다. 기록 없음과 점수 0을 구분한다.
- 화면: `ReMindRecordsController` + `Assets/Prefabs/UI/ReMindRecords.prefab`. 개요(플레이 횟수 합계, 클리어 채보 수/전체, 기억 조각), 곡별 기록(곡을 이전·다음으로 넘기며 난이도별 최고 점수·랭크·최고 콤보·플레이 횟수·클리어 여부), 수집(보유 캐릭터와 장착 표시, 기억 조각).
- 조작: 버튼이 한 줄로 이어진다(탭 3개, 이전 곡, 다음 곡, HOME). 좌우로 이동, Enter로 선택, Esc로 Home.
- 씬: `ReMind.unity`의 캔버스 맨 위에 프리팹을 올리고 첫 내비 범위를 이 화면으로 바꿨다. **예전 갤러리 시안(GalleryLayout)은 지우지 않았다.** 불투명 배경에 가려져 있을 뿐이고, 스모크가 찾는 `TemporaryMenuActions`도 그 안에 그대로 있다.
- 빌더: `ReMindRecordsBuilder`(메뉴 ReMind/Build ReMind Records).

## Next

- 마스터 눈 확인: 배치, 글자 크기, 탭 전환.
- 갤러리 시안을 지울지, ReMind의 정식 모양으로 쓸지는 마스터 결정.
- `GallerySceneLayoutBuilder`를 다시 돌리면 첫 내비 범위가 갤러리로 돌아간다. 그 뒤에는 이 빌더를 다시 돌려야 한다.

## Blockers / 미검증

- EditMode 696개 중 695 통과(의도된 빈 채보 1개만 실패). 스모크 `GAME_PLAYMODE_SMOKE_PASSED`.
- 실제 화면 모양과 키보드 이동은 눈으로 미검증. 미커밋.

## 바뀐 파일

- 새 파일: `Assets/Scripts/Gameplay/Records/PlayRecordList.cs`, `Assets/Scripts/Gameplay/Demo/ReMindRecordsController.cs`, `Assets/Editor/ReMindRecordsBuilder.cs`, `Assets/Prefabs/UI/ReMindRecords.prefab`, `Assets/Tests/EditMode/Gameplay/PlayRecordListTests.cs` (각 .meta, `Assets/Scripts/Gameplay/Records.meta`)
- 수정: `Assets/Scenes/ReMind.unity`, `Assets/Docs/ScreenFlow.md`, `Assets/Docs/GameIA.md`
