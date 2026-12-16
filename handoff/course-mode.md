---
owner: claude
status: review
branch: main
updated: 2026-12-16
---

# 연속 도전(코스 모드) 최소 틀

곡 여러 개를 이어 치고 게이지를 이어받는 최소 틀. 코스 정의는 SO, 진입은 곡 선택의 임시 버튼.
ROADMAP의 "A곡 조건 달성 → B곡 전환 → 해금 저장" 경로(W10)와는 다른, 단순한 코스 진행이다.

## Done

- `Assets/Scripts/Gameplay/Course/`
  - `CourseRun`(순수 C#): 지금 스테이지, 이어받을 체력, 상태(진행·클리어·실패). 스테이지를 클리어하면 끝 체력을 다음으로 넘기고,
    실패하거나 클리어하지 못하면 코스가 끝난다.
  - `CourseDefinition`(SO): courseId, title, gaugeRule, stages(musicId·difficultyId). `CourseLibrary`(SO): 코스 목록.
- 게이지 이어받기: `GameplaySessionState.StartHealthOverride`(새 시작의 체력을 규칙의 시작값 대신 지정, 최대 체력으로 제한).
  `GameFlowController`가 시작 준비 때 `AppRoot.CourseStartHealth`를 넣는다. `GameResultSnapshot.EndHealth`를 추가했다.
- `AppRoot`: `TryStartCourse`, `TryStartNextCourseStage`, `ActiveCourse`, `CourseStartHealth`. 다른 경로로 곡을 고르면(`SelectSong`) 코스는 버려진다.
- 결과 화면(`ResultMenuActions`): 다음 스테이지가 있을 때만 NEXT 버튼이 켜지고 누르면 다음 곡으로 간다. 코스 중에는 RETRY를 숨긴다.
- 곡 선택: `MusicSelectController.StartFirstCourse()`가 라이브러리의 첫 코스를 시작한다. 모든 스테이지 곡이 있고 플레이 가능한지 먼저 본다.
  `MenuNavigationSceneBinder`가 검색창 아래에 `Course Button`("연속 도전 (임시)", 마우스 전용)을 만들고 라이브러리와 결과 버튼을 연결한다.
  batchmode로 실행해 `MusicSelect.unity`(+278줄), `Result.unity`(+2줄)를 저장했다. `Home.unity`는 안 건드렸다.
- 샘플 데이터: `Assets/Data/Courses/SampleCourse.asset`(lament_rain hard → super_ambulance hard, 게이지는 기존 `DevelopmentHardGameRuleConfig`),
  `CourseLibrary.asset`. 곡·게이지 선택은 틀 확인용 샘플이다.
- 테스트 `CourseRunTests` 4개.
- 검증(batch, 2026-12-16): EditMode 703/704(의도된 빈 채보 1개만 실패), 플레이 스모크 `GAME_PLAYMODE_SMOKE_PASSED`(일반 플레이 흐름).

## 임시로 정한 규칙 (마스터 결정 필요)

- 코스 스테이지 결과는 결과 화면에 보이지만 **아무것도 저장하지 않는다**(플레이 횟수·최고 기록·램프·기억 조각·해금 없음). 코스 클리어 기록도 저장하지 않는다.
- 코스 중에는 장착 캐릭터의 능력·게이지를 쓰지 않고 코스의 게이지만 쓴다. 해금 도전(Special Hard)도 걸리지 않는다.
- 스테이지를 "클리어"(그 게이지의 클리어 조건)해야 다음으로 간다.
- 일시정지의 처음부터·F5 빠른 재시작은 막지 않았다. 그 스테이지를 이어받은 체력으로 다시 친다.
- Storm 게이지는 코스에 쓸 수 없다(시작값을 스스로 만들어서 이어받기 미지원. 검증에서 거부).
- 자동 플레이로도 코스가 진행된다(저장이 없어서 허용).

## Next

- 미검증: 코스를 실제로 쳐 본 적이 없다. 임시 버튼 위치·겹침, 1스테이지 클리어 뒤 NEXT, 2스테이지 시작 체력, 실패 시 종료, 중단 후 일반 곡 선택.
- 결과 화면에 "코스 1/2" 같은 진행 표시와 코스 최종 결과 화면이 없다.
- 코스 목록 화면, 키보드 진입, 저장 형식(코스 기록)은 위 결정 뒤에 만든다.

## Blockers

- 없음

## 바뀐 파일

- 새 파일: `Assets/Scripts/Gameplay/Course/*`, `Assets/Data/Courses/*`, `Assets/Tests/EditMode/Gameplay/CourseRunTests.cs`
- 수정: `AppRoot.cs`, `GameplaySessionState.cs`, `GameResultSnapshot.cs`, `GameFlowController.cs`, `MusicSelectController.cs`,
  `ResultMenuActions.cs`, `MenuNavigationSceneBinder.cs`, `MusicSelect.unity`, `Result.unity`
