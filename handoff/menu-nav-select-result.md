---
owner: claude
status: review
branch: main
updated: 2026-12-16
---

# 곡 선택·결과 화면을 메뉴 통합 시스템에 올리기

담당: claude · 메뉴 통합. 메뉴 통합 시스템(`MenuNavigationController`, `NavigationScope`, `NavigationNode`)에 붙지 않았던 곡 선택과 결과 화면을 올렸다. 기준 커밋은 `8f0ba01`(작은 정리 묶음 포함)이다.

## 마스터 결정 (12-14)

- 곡 선택 키: 위아래 곡 이동, 좌우 난이도 이동, Enter 또는 Space 곡 시작, Tab 검색창, Shift 카테고리 폴더 열기.
- 옵션 패널(노트 속도 등)을 여는 키는 오른쪽 Shift. 그래서 카테고리는 왼쪽 Shift로 해석했다.
- 결과 화면은 RETRY와 MUSIC SELECT 한 줄, 좌우 이동.

## Done

- 곡 선택(`MusicSelectController`)
  - 범위 3개. `selectScope`는 Play 노드 하나만 가진다. 방향키는 곡 목록이 쓰므로 포커스는 움직이지 않는다. Enter는 시스템이 Play의 onClick을 실행하고, Esc는 `selectScope`의 onCancel이 `Back`을 부른다. 화면 코드의 Esc, Enter 읽기는 지웠다.
  - 화면이 직접 읽는 단축키: F10, Space·숫자패드 Enter(시작), Tab(검색), 왼쪽 Shift(분류), F, R, T, Q, E, 위아래(곡), 좌우(난이도). 다른 범위(설정창, 알림창, 분류, 검색)가 위에 있으면 읽지 않는다.
  - 좌우 Shift의 난이도 이동은 없앴다. 오른쪽 Shift는 옵션 패널용으로 비워 뒀다(패널은 이 작업 범위 밖).
  - 왼쪽 Shift: 분류 버튼 5개(`categoryScope`, 세로 0~4줄)로 포커스가 간다. 지금 분류에서 시작하고, 위아래로 고르고, Enter로 정하면 닫힌다. Esc나 왼쪽 Shift로도 닫힌다. 새 창은 만들지 않고 기존 분류 버튼을 썼다.
  - Tab: 검색창(`Search Field`, 새로 추가)으로 포커스가 간다. 제목·아티스트에 글자가 들어 있는 곡만 남는다(대소문자 무시). Enter·Tab은 검색어를 두고 닫고, Esc는 검색어를 지우고 닫는다. 가려진 곡(???)은 검색 중에는 나오지 않는다.
  - 마우스로 다른 버튼을 누르면 선택이 그 버튼으로 가므로, 매 프레임 Play로 되돌린다(`KeepFocusOnPlay`). 정리 묶음의 "분류 클릭 직후 Enter" 문제도 이걸로 막힌다.
  - 설정창과 알림창은 화면의 네비게이션에 쌓이고, 닫으면 Play로 돌아온다.
- 결과(`ResultMenuActions`): 첫 선택 지정 코드를 지우고 범위에 맡겼다. RETRY(0칸), NEXT(1칸, 꺼져 있어 건너뜀), MUSIC SELECT(2칸). 첫 선택은 MUSIC SELECT, Esc는 곡 선택으로.
- 씬 연결은 `Assets/Editor/MenuNavigationSceneBinder.cs`(메뉴 `REmind/Bind Menu Navigation (Music Select, Result)`)가 한다. 다시 돌려도 된다. `ResultSceneDataBinder`, `ResultSceneLayoutBuilder`도 이것을 부른다. Unity batchmode로 실행해 `MusicSelect.unity`, `Result.unity`를 저장했다. Unity가 씬을 다시 저장하면서 `Sort Filter Label` 블록 위치가 옮겨져 diff가 크다.
- 예약 키는 바꾸지 않았다. Tab, Space, Shift는 곡 선택에서만 쓰고 연주 중에는 쓰지 않아 레인 키와 겹치지 않는다. F10만 예약인 채로 둔다.

## 검증

- EditMode 전체: 12-14 15:42, 659개 중 658 통과. 실패 1개는 의도된 빈 채보(`GameScene_WiresFullSongAndFlow`).
- 검증 완료(12-15 마스터 실플레이): 곡 선택 키 입력과 결과 화면을 거쳐 돌아오는 흐름, Game 빌드.

## Next (마스터 실플레이 확인)

- Tab을 누른 직후 검색창이 바로 닫히지 않는지(여는 Tab이 글자 입력으로 남을 수 있어 보호 코드를 넣었다), 한글 입력, Esc·Enter·Tab으로 닫기.
- 분류에 포커스가 갔을 때 눈에 보이는지. 버튼의 기본 선택 색만 쓰므로 약할 수 있다.
- 검색창 위치는 임시다(정렬·필터 라벨 바로 아래). 배치가 정해지면 옮긴다.
- 옵션 패널(오른쪽 Shift)은 아직 없다.
- `ScreenFlow.md`와 `ui-flow-decisions.md`의 키 표기(Shift 난이도 등)는 고치지 않았다.

## 12-16 재확인

- 후보 목록에 이 작업이 다시 올라와 현재 상태를 확인했다. 이미 `93193ba`로 커밋돼 있고 씬에 연결돼 있다
  (MusicSelect: 범위 3·노드 7, Result: 범위 1·노드 4. Result의 네 번째 노드는 스토리 알림 버튼).
- 클릭 직후 Enter: 곡 선택은 `KeepFocusOnPlay`가 막는다. 결과는 Enter 경로가 EventSystem 하나뿐이고 씬 전환이 재진입을 막는다(코드로 확인, 실플레이 아님).
- `ResultSceneLayoutBuilder`가 NEXT 버튼을 만든 직후 끄게 했다(다시 돌려도 켜지지 않는다). 빌더를 다시 돌려 보지는 않았다(미검증). 씬은 안 건드렸다.
- 검증(batch, 12-16 12:36): ChartCore 158/158, 컴파일 오류 없음.

## Blockers

- 없음. 커밋은 마스터 지시 대기.
