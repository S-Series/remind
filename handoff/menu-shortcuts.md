---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# 메뉴 단축키를 한 곳으로 모으기

담당: claude · UI 파이프라인. 마스터 지시(12-15): "우리가 설계한 동작들을 연결하고, 단축키를 한 곳으로 모으자." 화면 배치는 건드리지 않았다. 씬과 프리팹은 바꾸지 않았다(등록은 전부 실행 중 코드).

## Done

- 키 표는 `Assets/Scripts/Common/UI/MenuKeys.cs` 한 곳이다. `MenuAction`(동작 이름)마다 키를 적는다. 메뉴 키를 바꾸려면 이 파일만 고친다. 레인 키는 플레이어 설정이라 `GameSettings`에 그대로 있다.
- 전달은 메뉴 통합 시스템이 한다. 화면은 `NavigationScope.SetShortcut(동작, 처리)`로 등록하고, `MenuNavigationController.Update`가 **지금 맨 위 범위에만** 보낸다. 그래서 "위에 팝업이 있으면 읽지 않기"를 화면마다 검사할 필요가 없다. 한 키가 범위를 열거나 닫으면 그 프레임의 전달을 멈춘다(연 키가 새 범위에도 먹히지 않게).
- 옮긴 화면
  - 곡 선택: F10, Space·숫자패드 Enter, Tab, 왼쪽 Shift, 오른쪽 Shift, F, R, T, Q, E, 방향키. 검색 중 Esc·Tab, 분류 선택 중 왼쪽 Shift. 화면 코드의 키 읽기 19곳을 모두 지웠다.
  - 설정창: Q/E 탭, 옵션 패널의 오른쪽 Shift 닫기. 키 지정·자동 보정이 끝난 프레임의 키는 단축키로 치지 않는다.
  - 일시정지: Esc 계속, F10 설정. Home: F10 설정.
  - 범위가 없는 곳은 표만 같이 쓴다(`MenuKeys.Pressed`): 연주 중 Esc 일시정지, 알림창 Enter·Esc.
- 그대로 둔 것: 설정창의 키 지정과 자동 보정은 "아무 키나" 받아야 해서 키보드를 직접 읽는다. `PopupContext`(Esc)와 ChartMaker 입력은 범위 밖이다. Enter 선택과 Esc 뒤로는 전부터 EventSystem이 맡는다.
- 빠른 재시작(마스터 결정 12-15: **F5를 0.5초**): 연주 중에만 받는다. 길게 누르는 판정은 `HoldTrigger`(순수 C#), 키와 시간은 `MenuKeys`에 있다. 완료 전에 떼거나, 일시정지·화면 전환·창 포커스 이탈이면 취소되고 다시 눌러야 한다. 계속 누르고 있어도 한 번만 실행한다. 같은 프레임에 결과가 정해지면 결과가 먼저다. 기존 `GameFlowController.Restart()`를 그대로 부른다.
  - F5는 레인 키 예약 목록(`GameSettings.ReservedBindings`)에 넣었다. 예전 저장 파일에 F5 레인이 남아 있으면 빠른 재시작을 막고 레인 키로 둔다.
  - 진행 표시는 임시다. 기존 HUD 글자 끝에 `Restart 60%`를 붙인다. 전용 표시는 배치가 정해지면 만든다.
- 종료 확인 창(마스터 지시 12-15): `ExitConfirmPopup`. "게임을 종료할까요?"와 취소·종료, 기본 선택은 취소. Home의 종료 버튼(씬 연결은 그대로 `ExitGame`)과 Home에서 Esc로 연다. 취소·Esc는 Home으로 돌아간다. 전환 중이거나 설정창이 열려 있으면 열지 않는다.
  - 씬을 건드리지 않으려고 창을 코드로 만든다. Home 라벨(`storyStatus`)의 캔버스와 글꼴을 빌린다. **모양과 위치는 임시다.** 배치가 정해지면 씬이나 프리팹으로 옮긴다.
  - 이를 위해 `NavigationScope.SetCancelAction`(코드로 연결하는 Esc 처리)을 추가했고, `NavigationNode`가 코드로 붙었을 때 강조 그래픽 배열이 비어도 되게 했다.
- 테스트: `ExitConfirmPopupTests` 1개 추가(기본 취소, 취소·Esc는 종료 안 함, 종료만 실행). `MenuShortcutTests` 5개 추가(맨 위 범위에만 전달, 모든 동작에 키가 있음, F5·0.5초·예약, 길게 누르기 2개). `GameSettingsTests`의 예약 키 목록에 F5 추가. `MusicSelectScrollTests`는 키가 이제 네비게이션을 거치므로 네비게이션의 Update를 먼저 부르게 고쳤다(검사 내용은 그대로).

## 검증

- EditMode 전체: 12-15 11:20, 674개 중 673 통과. 단계별로도 돌렸다(단축키만 669/670, 빠른 재시작까지 672/673). 실패 1개는 의도된 빈 채보(`GameScene_WiresFullSongAndFlow`).
- 검증 완료(12-15 마스터 실플레이): 곡 선택 키, F10 설정창(Home·곡 선택·일시정지), Esc로 창을 닫을 때 종료 확인이 같이 뜨지 않음, Home 종료 확인 창(기본 취소·한글), 연주 중 F5 0.5초 재시작과 재시작 뒤 상태. 12-14의 메뉴 통합·설정창 확장도 같이 확인했다.

## Next

- 실플레이 확인(종료 확인): 창이 Home 위에 제대로 보이는지(한글 글꼴, 가림막, 버튼 강조), 설정창·캐릭터 창을 Esc로 닫을 때 종료 확인이 같이 뜨지 않는지, 빌드에서 종료가 실제로 되는지.
- 실플레이 확인(빠른 재시작): F5를 0.5초 직전에 떼기, 완료, 계속 누르고 있기, 누른 채 Esc. **연주 중에 `Restart()`를 부르는 것은 처음이다**(전에는 일시정지·결과에서만). 재시작 뒤 이전 판정·게이지·효과가 남지 않는지 본다.
- `ScreenFlow.md`의 빠른 재시작 제안(Backspace 0.8초)은 고치지 않았다.
- 실플레이 확인: 곡 선택의 모든 키, 검색창을 Tab으로 열고 닫기, 옵션 패널을 오른쪽 Shift로 열고 닫기(연 키에 바로 닫히지 않는지), 설정창에서 레인 키를 Q나 E로 지정했을 때 탭이 넘어가지 않는지, 일시정지에서 설정을 Esc로 닫을 때 게임이 같이 풀리지 않는지.
- `GameSettings.IsReservedBinding`의 예약 키 목록은 `MenuKeys`와 따로 적혀 있다. 지금 값은 서로 맞다. 메뉴 키를 바꿀 때 같이 본다.

- 12-15 후속: 종료 확인 창과 빠른 재시작 표시는 프리팹으로 옮겼다. [기록](formal-play-ui.md).

## Blockers

- 없음. 커밋은 마스터 지시 대기.

## 커밋 (마스터 지시 12-15, push 안 함)

1. `refactor: route menu shortcuts through the navigation scopes`
2. `feat: add hold-to-restart on F5 during play`
3. `feat: confirm before quitting from Home`
4. `docs: record menu shortcut handoff`

`Assets/Art/Fonts/NanumMyeongjo SDF.asset`은 이번에도 넣지 않았다.
