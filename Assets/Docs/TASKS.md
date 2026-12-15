# ReMind Tasks

> 상태: Working Document  
> 현재 작업과 바로 다음 작업만 기록한다.

## 현황 — 2026-12-14 (시작점 `main` `55331a1`)

> [한 판의 구현 현황·결정 목록](PlaySession.md)과 [공동 작업 기록](../../handoff/work-log.md)에서 기능별 상태와 담당자를 확인한다.
> 이 절이 현재 작업 기준이다. 아래 날짜별 절은 당시 기록으로 보존한다.
> 에이전트용 요약은 [`handoff/current-state.md`](../../handoff/current-state.md)에 있다.

**곡·난이도별 최고 램프를 최고 점수와 독립 저장한다(진행 v7, 3d45f23).** [작업 기록](../../handoff/clear-lamp.md)
- 15:01 랭크 변경 포함 Unity EditMode 선별 106/106 통과. [기능별 커밋 내역](../../handoff/publish-gameplay.md) 참조.
- 14:23 Unity EditMode 전체 644개 중 643 통과. 의도된 빈 채보만 실패했다. 이후 테스트 6건을 추가하고 14:27 관련 54개를 재실행해 모두 통과했다.
- 실플레이와 최신 두 제품 빌드는 미검증이다. 아래는 램프 변경 전 기록이다.

- 브랜치는 로컬·원격 모두 `main`만 남겼다. 작업용 worktree와 `agent/*` 브랜치는 정리했다.
- 12-10 커밋은 모두 push됐다. 12-14 09:30 기준 로컬 `main`과 `origin/main`이 같은 `1a2ff4b`다.
- 2026-12-14 09:34 EditMode 전체 실행은 커밋 `1a2ff4b` 기준 **615개 중 612 통과, 실패 3**
  (`Logs/EffectBaselineResults/20261214-093119-5f1e7016`, git 미추적).
  - 의도된 실패 1: 빈 채보 `EffectBaselineTests.Acceptance("GameScene_WiresFullSongAndFlow")`. 고치지 않는다.
  - 새 실패 2: `GameRuleSessionConfigTests.DefaultGaugeAssetStartsAtZeroWithExistingProvisionalRules`,
    `...DevelopmentHardAssetHasExplicitGaugeRulesWithoutChangingNormal`. 커밋 `fa47d95`가
    `DefaultGameRuleConfig.asset`의 `gaugeType`을 Storm(3)으로 바꿔 둔 것이 원인이다. 테스트가 맞고 에셋이 틀렸다.
- 같은 날 09:40, 미커밋 12-14 폭풍 변경(Default를 Normal로 복구, `non`이 Storm 에셋 사용)이 들어간 작업 폴더로 다시 돌린 결과는
  **615개 중 613 통과, 실패 2** (`Logs/EffectBaselineResults/20261214-093742-03a02a7a`). 위 새 실패 2개는 사라졌고,
  `CharacterAbilityStatsTests.AuthoredNonUsesNeutralDevelopmentStatsAndBaseGauge`가 새로 실패한다
  (`non`의 게이지 시작값 0을 기대, 실제 100). `non`의 임시 Storm 연결 때문이다. 실행 중에도 작업 폴더가 바뀌고 있었으므로 커밋 뒤 다시 돌려야 한다.
- `Play`·`Chart` Windows 빌드: 2026-12-14 09:35~09:37 batchmode로 둘 다 성공(`Logs/ProductBuilds/`).
  Game 빌드에 `REmind.ChartMaker.dll` 없음, ChartMaker 빌드에 `REmind.Gameplay.dll` 없음.
  Game 빌드는 `1a2ff4b` 코드로 컴파일됐고, ChartMaker 빌드에는 미커밋 폭풍 수치 변경(`StormGaugeSettings.cs`)이 섞였다.
  실행 파일을 직접 켜 보지는 않았다(미실행).
- 같은 날 12:07, 12-14 미커밋 변경 전체(폭풍 50%·전용 에셋, 게이지 바, 롱노트 틱, 스토리 해금 조건)가 들어간 작업 폴더에서
  **635개 중 634 통과, 실패 1**(의도된 빈 채보). `Logs/EffectBaselineResults/20261214-120703-8de80285/results.xml` 참조.
  `AuthoredNonUsesNeutralDevelopmentStatsAndBaseGauge`는 임시 Storm 연결과 시작 체력 100을 확인하도록 바뀌어 통과했다.
  2026-12-15 마스터 결정으로 `non`과 테스트 기대값을 Normal 시작 0으로 복구했다. Storm 에셋은 폭풍 캐릭터용으로 남긴다.

### 2026-12-08 ~ 2026-12-14 구현 및 검증 이력

| 날짜 | 작업 | 검증 | 기록 |
| --- | --- | --- | --- |
| 12-08 | W1 기준선: 컴파일, 두 곡 smoke, `ManualTestPlaySmoke`, `Play`·`Chart` 빌드 | 통과(EditMode만 기존 실패 11) | [W1Baseline.md](W1Baseline.md) |
| 12-08 | 구형 채보 리더 삭제: v6·v7·병렬 JSON·txt | EditMode | 커밋 `bd4d85b` |
| 12-09 | v8 짝 Effect 파일 리더 삭제. 읽기는 v1~v3 `.rd`만 | EditMode | `handoff/remove-v8-effect-reader.md` |
| 12-09 | 테스트 환경 통일 `EditModeIsolatedFixture`. 기존 실패 11 → 1(의도된 빈 채보) | EditMode | `handoff/test-env-unify.md` |
| 12-09 | W9 런타임 `Find` 계열 호출 27 → 0 | EditMode | `handoff/w9-find-cleanup.md` |
| 12-09 | 폭풍 게이지(`HealthGaugeType.Storm`): 시작 100, 시간 감소, 판정 증감, Miss 관성, 곡 끝 0 초과면 클리어 | EditMode + 12-10 실플레이 | `handoff/storm-gauge.md` |
| 12-09 | `GameSettings` + `IGameSettingsStorage`, 공용 `SettingsPopup`(홈·곡 선택·일시정지), 노트 속도·화면 보정·Early/Late 표시. 구 설정창 삭제 | EditMode + 12-10 실플레이 | `handoff/player-settings.md` |
| 12-09 | Normal 게이지 노트 수 보정(기준 노트 200) | EditMode. 실플레이 체감은 미확인 | `handoff/normal-gauge-scale.md` |
| 12-09 | 롱노트 판정선 처리: 누르는 중 판정선에서 자르기, 놓치면 어둡게 흘리기, 다시 잡기 | EditMode + 12-10 실플레이 | `handoff/long-note-clip.md` |
| 12-10 | 폭풍 게이지 디버그 오버레이(에디터·Development Build, `F3`) | 12-10 실플레이 | `handoff/storm-gauge-debug-overlay.md` |
| 12-10 | 폭풍 수치를 전부 10%로: 초당 0.15, Perfect+ +0.25, Perfect +0.2, Great +0.1, Miss -0.9, 체력 35 이하 Miss -0.5. 관성(반감기 800ms, k 0.5, 상한 ×3)과 기준(노트 1000, 120초)은 유지 | 12-10 실플레이 | `handoff/storm-gauge.md` |
| 12-11 | Game·TestPlay의 Floor 단타를 `Floor_IG`로 통일 (`1a2ff4b`) | 화면 미검수 | `handoff/floor-tap-prefab-link.md` |
| 12-14 | 폭풍 수치 50% 확정. Storm 전용 시작 100, Default는 Normal 복구, `non`은 임시 Storm | EditMode | `handoff/storm-gauge.md` |
| 12-14 | Game 씬 폭풍 게이지 바 | EditMode, 실제 배치 미검수 | `handoff/storm-gauge-bar.md` |
| 12-14 | Hold·LongScratch 16분음표 틱, 점수·게이지 가중치 1/4 | EditMode | `handoff/long-note-ticks.md` |
| 12-14 | 스토리 해금 조건과 플레이어 기록 조회 | 관련 테스트 11/11, 화면 미연결 | `handoff/story-unlock-conditions.md` |

### 앞으로의 작업 체크리스트 (2026-12-14)

**[결정]** 표시는 마스터 결정이 있어야 시작할 수 있는 항목이다.

1. [ ] **실플레이 검수(마스터).** 폭풍 감소·저체력·게이지 바 위치와 겹침, 롱노트 틱 콤보·재합류·이펙트, Floor 단타 표시를 확인한다. 커밋 내역과 남겨 둔 폰트는 [현재 상태](../../handoff/current-state.md) 참조.
2. [ ] **현재 소스로 재검증.** `Play`·`Chart` 빌드와 상대 제품 DLL 제외를 확인하고 커밋된 소스로 EditMode를 다시 실행한다.
3. [ ] **화면 정리.** 즐겨찾기 키, 정렬·필터 값 표시, Home·결과 중복 버튼, 설정 키 F10 통일. 현재 곡 선택은 O 키다.
4. [ ] **스토리 읽기.** 항목 데이터·숨김 표시, 읽음 저장, 목록·본문, 결과 알림을 구현한다. [해금 조건](../../handoff/story-unlock-conditions.md)은 재사용한다.
5. [ ] **곡별 옵션과 빠른 재시작 [결정].** 패널 키와 재시작 키·누르는 시간을 결정한다.
6. [ ] **ChartMaker 수동 검수(마스터, W4).** Chart Data 팝업, 저장·열기, 노트 끌기, 박스 다중 선택, Manual Test Play 왕복을 확인하고 결함마다 재현 절차를 남긴다.
7. [ ] **기록·수집과 판정 상세 [결정].** ReMind 메뉴의 항목 범위를 정한다. [화면 결정](../../handoff/ui-flow-decisions.md) 참조.

### 추가 결정과 보류 항목

1. [x] [랭크 확장](../../handoff/rank-grades.md). SS+부터 A까지 확정 기준을 적용했다. 95% 미만은 기존 B·C·D를 유지한다. 신규 랭크 이미지는 보류한다.
2. [ ] **시스템 게이지 골격 [결정].** 한 판에 하나, 클리어·실패에 관여 가능(12-08 확정).
   곡이 게이지를 지정하는 위치(`data.json` 난이도 항목의 `systemGaugeId` 추천)는 미확정이다.
3. [ ] **폭풍 후속 [결정].** 캐릭터 이름·초상화·소유 방식, 기준 길이 120초와 관성 반감기 800ms·k 0.5·상한 ×3을 검토한다.
4. [ ] **상점·가격·재화 정책 [결정].** `TryPurchaseSong`(차감+소유 원자 저장)은 있다. 가격, 재화 획득, 상점 UI가 미정이다(W6).
5. [ ] **`.rd.bak` 처리 [결정].** 아래 12-08 절의 정리 제안 1번. 삭제와 `.gitignore` 추가 여부.
6. [ ] **`Test.cs`·DemoPlay fixture 유지 여부 [결정].** W9 남은 항목. `TempLoader`, static `ChartManager`도 같이 본다.
7. [ ] **Normal 게이지 값 검토 [결정].** 기준 노트 200, 상하한 없음은 임의값이다. 실플레이 체감 미확인.
8. [ ] **롱노트 후속 [결정].** 유지 이펙트, 고BPM 틱 간격, End release 유지 여부를 검토한다.
9. [ ] **연속 도전·히든곡 (W10 보류).** 첫 출시 이후로 미룸(12-08).

W5(출시 콘텐츠), W8(Player 성능 기준선)은 순서가 오면 [ROADMAP.md](ROADMAP.md)의 표를 따른다.

## 현황 — 2026-12-08 (기준 `d51cbef`)

> 2026-12-08 당시 기록이다. 현재 기준은 문서 맨 위 현황과 체크리스트다.
> 작업 단위 W1~W10은 [ROADMAP.md의 작업 단위](ROADMAP.md#작업-단위-w1w10--2026-12-08)와 같다.

**제작→출력→Game 플레이→결과 저장 흐름은 코드와 자동 검사 기준으로 이어져 있다.
지금 막는 것은 기능이 아니라 최신 커밋의 검증 공백, 실제 PC 수동 검수, 기획 결정이다.**

- 최신 커밋 `d51cbef`(2026-12-07, 메시지 `.`)는 179개 파일, +9,622/−1,370줄이다.
  이 상태 전체에 대한 EditMode 전체 실행·두 제품 빌드 기록은 없다. 마지막 전체 통과는
  2026-10-11의 EditMode **355/355**다. 그 뒤 테스트가 추가되어 현재 테스트 속성은
  정적 집계로 491개다.
- 본문이 가리키는 `Logs/...` 검증 보고서는 저장소에 커밋되지 않았고 마스터 PC의
  `C:\Projects\remind`에도 없다. 아래 "부분 검증"의 숫자는 MIGRATION.md 기록이며
  원본 산출물로 다시 확인할 수 없다.
- Unity 실행(EditMode·PlayMode·빌드·수동 검수)은 마스터 PC에서만 가능하다.
  **W1(최신 기준선 재확정)은 그 PC에 Unity가 준비될 때까지 보류 중이며 미검증이다.**

### 2026-11-05 ~ 2026-12-07 작업 상태

상태 구분: **부분 검증** = 해당 묶음의 집중 검사만 통과(기록상), **미검증** = 자동·수동
검사 기록 없음. 어느 항목도 `d51cbef` 전체 기준의 EditMode 전체·제품 빌드·Player
수동 검수를 거치지 않았으므로 W1 전까지 "완료"로 계산하지 않는다.

| 날짜 | 작업 | 구현 | 검증 상태 | 근거·남은 확인 |
| --- | --- | --- | --- | --- |
| 11-05 | InGame Hold의 박스형 `Long_CM` | 반영 후 11-23 Long Box로 대체 | 미검증 | MIGRATION 이전 기록. 판정 상태별 표시 미연결 |
| 11-13 → 11-17 | Knob 리본: 11-13 편집 필드 한정 → 11-17 In-Game·Game에 공용 `KnobPathView`로 복원 | 반영 | 미검증 | 리본 렌더 순서·Game 화면 외관 확인 필요 |
| 11-16 | ChartMaker 화면 명칭(Preview=왼쪽 편집, In-Game=오른쪽) | 문서·직렬화 이름 정리 | 해당 없음 | MIGRATION 기록 |
| 11-17 → 11-22 | ChartMaker Manual Test Play: 추가 로딩 → `TestPlay.unity` 단독 씬 왕복, `ChartMakerTestPlayTransfer`로 편집 상태 보관·복원 | 반영, `Chart` 프로필에 TestPlay 씬 추가 | 부분 검증 | `ManualTestPlaySmoke`(카메라 이미지 비교) 존재. 원본 실행 기록 없음. 실제 키 입력·청음·복귀 후 편집 보존은 W4 |
| 11-22 | Test Play 복귀 UI 입력 오류(3D TMP raycast, 파괴된 카메라 포인터) 수정 | 반영 | 미검증 | `ChartActionLifetimeTests` 추가. 실행 기록 없음 |
| 11-23 | Air Value → IG Body 높이(`AirNoteHeight`), Runtime Package `AirValue` 전달 | 반영 | 부분 검증 | 집중 48/48, IG 전용 정정 후 15/15. 기존 패키지는 재Export 전까지 기본값 1 |
| 11-23 | 좌우 Floor Long 입체 Box(`FloorLong_IG`/`_CM`) | 반영 | 부분 검증 | 관련 EditMode 97/97, Floor Long·Manual 왕복 smoke. 원본 Unity 조작·Player 재빌드 안 함 |
| 11-23 | 일반 Long Tap 연결 Box 몸체(`Long_IG`/`_CM`, `BoxNote.shader`) | 반영 | 미검증 | `LongCMRibbonTests` 추가. 실행 기록 없음 |
| 12-07 | 판정 창 `JudgeWindows`·`NoteJudgeWindowProfile`·`JudgeResult`·`HitSoundClip`을 Gameplay → Common으로 이동 | 반영. `JudgementWindows/*.asset` 수치 변화 없음(클래스 식별자만 변경) | 미검증 | Game·Manual Test Play가 같은 에셋 공유. 컴파일·에셋 직렬화 확인은 W1 |
| 12-07 | 신규 곡 `super_ambulance`(`test`, NotHidden) 카탈로그 등록 | 반영 | 미검증 | Extra만 실제 채보. Easy·Normal·Hard·Chaos는 노트 0개인데 곡이 `test`라 노출될 수 있음(미확인) |
| 12-07 | `Remind > Music Folder` 곡 폴더 생성 메뉴(`MusicFolderCreator`) | 반영 | 미검증 | MusicContent.md에 사용법 기록 |
| 12-07 | MusicSelect 곡 목록 위·아래 순환 스크롤과 반복 행 | 반영 | 미검증 | `MusicSelectScrollTests` 추가. 실행 기록 없음 |
| 12-07 | 기타: `InputSystem_Actions`, `QualitySettings`, Note 프리팹 이름 `_IG` 정리 | 반영 | 미검증 | W1 빌드·스모크에서 함께 확인 |
| 12-08 | ChartMaker 박스 다중 선택: 빈 곳 드래그=박스 선택, 선택된 노트 드래그=묶음 시간 이동, 방향키 묶음 이동(좌우는 Tap·Long Tap·Air만), Delete 묶음 삭제. 각각 Undo 1단계, 하나라도 못 옮기면 전부 원복 (`ChartPlacementController.Group.cs`) | 반영 | 부분 검증 | EditMode 567 중 562 통과(알려진 실패 5개 동일), `ChartMakerMultiSelectionTests` 2개 추가. 실제 화면의 박스 표시·마우스 조작은 미확인. 같은 시각 Knob 2점 묶음 이동은 거부됨 |

### 발견한 문서·데이터 불일치

- **판정 창 수치 — 해결(2026-12-08):** 마스터가 코드·에셋 값 `JudgeWindows(40, 80, 130, 175)`를
  기준으로 확정했다. `RhythmSystem.md` §5를 이 값으로 고쳤다. 이 문서 이전 절의
  ±50ms/±100ms 표기는 당시 기록이다.
- **백업 파일 커밋:** `super_ambulance/Extra.rd.bak`(+`.meta`)과 `i/hard.rd.bak`(+`.meta`)이
  저장소에 있다. ChartMaker 저장(`ChartEffectFileStore`)이 덮어쓰기 직전 버전을
  `<채보>.rd.bak`으로 남기는 복구용 파일이며, 불러오기 실패 시 `FileToChart`가 읽는다.
  `super_ambulance/Extra.rd.bak`은 마지막 저장 직전 판이다(revision과 27마디의 4줄만 다름).
  `i/hard.rd.bak`은 9/29 커밋된 옛 판이다(revision, `level`·`author` 없음, `difficultyId` 있음).
- **난이도 파일명 대소문자:** MusicContent.md는 `Hard.rd`로 고정하지만
  `designant/hard.rd`, `designant/rmp/hard.rmp.json`, `i/hard.rd`, `i/rmp/hard.rmp.json`은 소문자다.
  Windows는 대소문자를 구분하지 않아 동작하지만 Git·다른 OS·도구에서는 위험하다.

### 정리 제안 (마스터 결정 후 별도 작업, 이번 PR은 파일을 건드리지 않음)

1. `.rd.bak` 처리: `Extra.rd`와의 차이를 마스터가 확인한 뒤 필요 없으면 두 `.bak`과
   `.meta`를 삭제하고 `.gitignore`에 `*.rd.bak`, `*.rd.bak.meta`를 추가한다.
   `.bak`은 ChartMaker 저장 실패 복구용이므로 로컬에는 남아도 되지만 커밋 대상은 아니다.
2. 파일명 통일: `hard.rd`/`hard.rmp.json`을 `Hard.rd`/`Hard.rmp.json`으로 바꾼다.
   Windows에서는 `git mv hard.rd tmp.rd && git mv tmp.rd Hard.rd`처럼 두 단계로 바꾸고
   `.meta` GUID를 유지한다. 카탈로그·채보 내부 `difficultyId`·테스트의 `i/Hard` 경로를
   함께 확인하고 W1 기준선 안에서 재검증한다.
3. `super_ambulance` 빈 난이도 4개: 결정 2(출시 곡·난이도)에 따라 삭제하거나
   채보 완성 전까지 제외한다. 처리는 W5에서 한다.

## Game 안내 팝업 — 2026-11-04

- 공용 안내 팝업과 MusicSelect의 Puzzle 조건·잠금·소유권 부족·시작 오류 연결을
  완료했다. 기존 숨김 공개 정책을 유지하고, 독립 Overlay Canvas를 사용한다.
- 격리 Unity 집중 **11/11 통과**: 실제 UI 모듈 합성 Enter/Esc의 중복/즉시 닫힘 방지,
  배경 입력 차단, 선택 복원, 재열기·비활성화, 실제 씬 raycast·스크롤 초기화·씬 정리.
  격리 ProjectSettings 25개 파일은 복원했고 원본 ChartMaker 설정 3개 값은 동일했다.
- 최종 Overlay의 정상 합성 캡처는 미확보다. 오프스크린 Camera 변환 이미지는
  실제 Overlay 외관 증거로 사용하지 않는다. Player 물리 키·외관 확인은 남는다.
  범위와 중간 fixture 수정은 [검증 기록](../../Logs/GameNoticePopup/20261104/README.md)에 있다.

## 순차 작업 완료 기록 — 2026-10-12

- [Result 검토](../../Logs/IntegrationBaseline/20261012-result-current/README.md)는
  씬 `bae4ffa...`의 revised 0/10초·missing UI를 확인했다. `Animator.Update`로
  15° 회전과 17,234픽셀 변화를 확인했으며 실시간 Player 검수는 아니다.
  이후 사용자 씬 추가 편집은 재검증하지 않았다. Rank 텍스트 삭제 등 UI 의도를 보존한다.
- [원본 smoke와 binder](../../Logs/IntegrationBaseline/20261012-access-smoke/README.md)는
  Masked 곡 미리듣기·플레이 차단, `i/Hard` 실패→Retry→AutoPlay 결과·저장 재로드,
  Hard·Effect 실패·컴포넌트 비활성화 경로를 통과했다. binder는 필수 참조 37개 보존,
  난이도·판정 수·비율 배열 각각 4개와 선택 Rank 참조 null을 확인했다.
  이 결과도 격리된 `bae4ffa...` 씬 기준이다. `RhythmSystem.md`의 CenterHold 자동 End와
  `Assets/Art/UI/ResultUI/README.md`의 실제 폴더 안내를 수정했다.
- [AttemptId receipt v6](../../Logs/IntegrationBaseline/20261012-settlement-receipts/README.md)는
  현재 결과 기록·첫 클리어 조각·해금과 receipt의 원자 저장, 동일 ID 재적용 방지,
  충돌 거절·v1~v5 이행과 AppRoot의 중복 첫 클리어 표시 방지를 확인했다.
  집중 **88/88**과 후속 별도 **2/2**가 통과했고 독립 검토에서 핵심 결함은 발견되지 않았다.
  시작 snapshot 없는 legacy 결과는 receipt가 없다. 이력은 삭제하지 않으며,
  일반 보상·월드·소비처는 미연결이다. 경제 기능 추가 시 결과 hash 조건을 확장해야 한다.
- [v2 순수 Core 기준 기록](../../Tools/Performance/README.md)의 두 실행
  `Logs/Performance-20261012-v2-mixed-a2`·`Logs/Performance-20261012-v2-mixed-b`는
  혼합 채보 7노트·14입력·27판정(Perfect+ 25, Miss 2)을 확인했다.
  전체 6개 사례의 입력·trace 12파일이 두 실행에서 동일했다.
  Player 프레임·GC나 GameRule 점수·체력·콤보의 검증·성능 완료를 뜻하지 않는다.

## 첫 플레이 흐름 통합 기준선 — 2026-10-12

- 격리본의 실제 v1 곡 `i/Hard`에서 실패→Result→Retry 새 시도,
  pause/resume/restart→AutoPlay와 시간 도약으로 완주→곡 선택 복귀,
  임시 설정·진행·즐겨찾기 저장 재로드를 통과했다. 최초 Masked `designant`
  미리듣기 실패는 구 harness 가정이며, 격리 runner의 대상만 `i` 한 곡으로
  제한하고 assertion은 유지했다. 범위·중간 실패·로그는
  [검증 보고서](../../Logs/IntegrationBaseline/20261012-first-play-loop/README.md)에 남겼다.
- 기존 v2 집중 검사 60개가 통과했고, Home 정리 오류 수정 후 별도 재실행은
  [1/1 통과](../../Logs/IntegrationBaseline/20261012-first-play-loop/editmode-home-final.xml)했다.
  격리 전용 합성 입력 probe는 Space의 CenterTap/CenterHold와 RightShift의 선형
  Knob tracking·Step(목표 500ms, 입력 420ms)을
  [최종 4/4 통과](../../Logs/IntegrationBaseline/20261012-first-play-loop/editmode-input-adapter-v2-step.xml)했다.
  v2 package→Input System→RhythmInputRouter→Game 판정→세션에서 AutoPlay 없이
  모두 Perfect+를 확인했다. 장치 시각을 fixture에서 채보 0/420ms로 매핑한 검사로,
  DSP 실시간 동기화·물리 입력·렌더링 검수는 아니다.
- Game Player 빌드는 성공했다. Player 실행·실입력·청음·첫 사용자 검수는
  미검수이며, 자동 완주는 사람의 실시간 클리어를 검증하지 않는다.
  출하 패키지 12개는 모두 v1이고, v2 중앙 Floor/Knob 입문 채보는 아직 없다.

## 아이템 인벤토리 통합 기준선 — 2026-10-11

- Game 전용 아이템 정의·카탈로그와 `player-progress-v1.json` 내부 v5 인벤토리를
  연결했다. 기억 조각은 `currency.memory_fragment`의 소비 가능한 `long` 잔액이다.
  v1~v4 클리어 이력은 최초 로드 때 한 번 옮기고, 이후 첫 클리어 1개는 기록·해금과
  원자적으로 저장한다. Auto Play와 재클리어는 지급하지 않는다. 소비 API는
  `AppRoot`의 기존 플레이어 저장소를 사용한다.
- [검증 기록](../../Logs/IntegrationBaseline/20261011-item-inventory/README.md)의
  동일 소스 고정본에서 Unity EditMode 전체 **355/355**, 별도 통합 probe **2/2**,
  Game Windows 빌드가 통과했다. 집중 검사 **87/87은 전체 355개에 포함**된다.
  Game 빌드에는 Gameplay DLL이 있고 ChartMaker DLL은 없다. ChartMaker 빌드는
  이번 변경에서 다시 실행하지 않았다. 이 설명 문서의 현행화는 검증 뒤 수행했으며
  실행 원본의 문서 해시에는 포함되지 않는다.
- 실제 사용자 저장 파일은 수정하지 않았다. 격리본의 설정 파일 5개가 Unity에 의해
  재직렬화되어 빌드 설정은 원본과 바이트 단위로 동일하지 않다. Bootstrap의 실제
  사용자 저장 경로를 사용하는 Awake, 소비 UI와 곡 전체 플레이는 미검증이다.
  일반 정산 ID·능력 배수의 지급 적용·월드 진행·소비 UI는 아직 연결하지 않았다.

## 독립 제품 정리 통합 기준선 — 2026-10-06

- 현재 작업트리의 `Assets`·`Packages`·`ProjectSettings`를 새 격리본에 고정했다.
  복사 직후 1,817개 파일의 SHA-256이 원본과 일치했다. 정리 전 1,838개 파일과
  검사 결과는 `Logs/IntegrationBaseline/20261006-cleanup-before/report.md`에 있다.
- 삭제된 씬을 Game 빌드 목록과 Editor Build Settings에서 제외했다. Game은
  Bootstrap·Home·MusicSelect·ReMind·Game·Result 6개, ChartMaker는 전용 1개
  씬으로 Windows 독립 빌드가 성공했다. 서로의 제품 DLL은 산출물에서 제외됐다.
  종합 Game 스모크는 NON 재시도 attempt ID 분리, Hard, Effect 실패, 컴포넌트
  비활성화까지 통과했고, 최종 Unity EditMode는 **159/159 통과**했다.
- 원본 Art·Data·Scenes·Prefabs 1,199개 파일은 정리 전과 해시 차이가 없다.
  `STORY_Button`은 삭제된 Story 씬으로 가는 호출을 유지하므로 제품 동선 결정이
  필요하다. 실제 Player의 화면·청음·물리 입력 검수도 남는다. 명령, 종료 코드,
  해시, 빌드 산출물, 중간 실패와 최종 결과는
  `Logs/IntegrationBaseline/20261006-cleanup-after/report.md`에 있다.

## Home 모달 Intro/Outro 통합 검증 — 2026-10-02

- `CharacterOverlay.prefab`과 `SettingsOverlay.prefab`에 공통
  `OverlayPresentation`을 연결했다. 기존 패널·아트 배치를 재생성하지 않았고,
  Home의 Option은 Settings 모달을 연다. 두 모달은 비축척 시간으로 Intro/Outro를
  진행하며 닫힘 완료 뒤 Home 탐색 Scope를 복원한다.
- Unity 6000.3.15f1 격리 복사본에서 두 프리팹만 바인딩해 원본에 반영했다.
  EditMode 전체 **158/158 통과**, Game PlayMode 스모크의
  `GAME_NON_PLAYMODE_SMOKE_PASSED`와 `GAME_PLAYMODE_SMOKE_PASSED`를 확인했다.
  스모크는 빠른 취소·중복 열기, Option 경로, `Time.timeScale=0`인 Intro,
  Settings 재지정 취소 후 모달 포커스 복원, 저장과 씬 이동 정리, Character 미리보기·
  BEGIN, 기존 Game/Result 경로를 검사한다. 로그와 결과는
  `Logs/IntegrationBaseline/20261002-overlay`에 있다.
- 같은 격리본에서 두 모달의 열린 상태와 Intro 중간을 1920×1080 PNG로 렌더링해
  패널이 화면 밖으로 잘리지 않는 것을 확인했다. 중간 상태는 표시 파라미터를
  편집기 렌더에 대입한 정적 프레임이며 실제 플레이 프레임 캡처가 아니다.
  Settings 하단 상태 문구와 Reset 버튼, 일부 Audio 라벨과 슬라이더의 겹침은
  기존 프리팹 배치에 남아 있다. 이번 바인딩 diff는 표시 컴포넌트·참조뿐이다.
  실제 입력 장치, 화면 비율별 UI, 청음은 별도 수동 검수 대상이다.

## 현황 검토 — 2026-09-30

아래 `978da3e` 기준과 당시 미커밋 상태는 9/30 검토 이력이다. 10/1 통합 경계
재검증은 `fd03463` 관련 사전 파일과 그 이후 작업 트리 수정본을 별도 격리본으로
비교했으며, 결과와 적용 시점은 아래 10/1 항목에 기록한다.

기준은 `main`의 `978da3e`(`Game 전환 연출과 설정 오버레이 통합`)다.
검토 시작 시 `a5f6026` 이후 로컬 변경을 조사했고, 마무리 중 새 커밋에 반영된 것을
확인했다. 해당 현황 검토를 마무리한 시점의 미커밋 변경은 TASKS/ROADMAP 두 문서였다.
**제작→출력→Game 플레이→결과의
핵심 경로는 구현되어 있으며, 최신 변경의 통합 검증과 실제 사용 검수, 출시 범위 결정이
다음 단계다.** 아래 이전 검토 및 Verified의 날짜별 기록을 보존한다.

| 이번 확인 대상 | 직접 확인한 근거 | 판정과 다음 작업 |
| --- | --- | --- |
| 최신 C# 컴파일 | `dotnet build remind.slnx --verbosity quiet`: 경고 0, 오류 0 | 컴파일 통과. Unity 실행·제품 빌드 성공을 대신하지 않음 |
| 설정 모달 | `AppRoot.TryOpenSettings`, Bootstrap용 Prefab Builder, 모달 Scope·씬 이동 정리를 검사하는 smoke 코드 | 구현 및 검사 코드 존재. 최신 산출물 대조는 A2 |
| Bootstrap·전환 | 새 버튼 입력 대기, 일반 전환 Intro 시작 0.25초 뒤 로드, 곡 선택 전용 흰 결정 경로 | 구현 확인. 실제 입력·느린 로드·실패/중단 검수는 A2/B1 |
| UI 에셋 재배치 | 커밋 직전 삭제된 `.meta` 359개와 신규 `.meta`의 GUID 대조: 333개 대응, 중복 대응 0 | 대규모 삭제 표시를 기능 삭제로 단정하지 않음. GUID 대응은 파일 내용·Unity import 검증과 별개 |
| 대응 없는 메타 | 폴더 24개, `score_compass.png`·`header_compass.png` 2개 | 두 이미지의 기존 GUID는 현재 Assets 텍스트 참조 검색에서 발견되지 않음. 삭제 의도·대체 이미지와 import 결과는 A1/A2에서 확인 |
| 미리보기 씬 경로 | 실제 `Assets/Scenes/prev/CrystalPreview.unity`; 생성기 `CrystalTransitionBuilder.ScenePath`와 문서는 `ReMind_CrystalPreview.unity` | 경로 불일치 확인. A1에서 기존 씬의 의도와 GUID를 확인하고 코드·문서 기준 통일 |
| 테스트/제품 씬 경계 | DemoPlay fixture, 별도 `prev/DemoPlay`, Play의 Game 씬 10개·Chart의 ChartMaker 씬 1개 | 제품 목록에 테스트/prev/Settings 씬 없음. 두 DemoPlay의 역할과 보존 기준은 A1에서 명시 |
| 검증 기록의 출처 | 로컬 `Logs`의 최신 test-run XML은 `GameFlowTests5/results.xml`: 2026-09-26, 90/90 | 문서의 09-29 114개 및 09-30 smoke는 격리 복사본 이력. 원본 산출물·대상 파일 대응은 아직 미확인이며 테스트 감소/회귀로 해석하지 않음 |

이번에는 Unity Test Runner, PlayMode, 제품 빌드, 화면/청음/물리 입력 검수를
재실행하지 않았다. 위 GUID 검사는 삭제→신규 경로 대응 조사이며 프로젝트 전체의
Missing Reference나 중복 GUID 검사를 통과했다는 의미가 아니다.

### 최신 커밋의 변경 묶음과 통합 경계

| 묶음 | 주요 파일/영역 | 함께 확인할 경계 |
| --- | --- | --- |
| 설정·오디오 | AppRoot, SettingsMenuController, LocalGameSettingsStore, HitSoundPlayer, SettingsOverlay Prefab/Builder | v1→v2 저장 이행, 영속 Canvas, 모달 닫기·씬 변경·입력 복원 |
| 시작·씬 전환 | BootstrapLoadingController, SceneTransitionController, Bootstrap, Crystal 표시기·애니메이션·셰이더 | 새 입력 1회 처리, Intro/Loop/Outro, 흰 화면, 실패·중단 정리 |
| 에셋·씬 재배치 | `Assets/Art/UI`, `Assets/Art/TransitionFX`, `Assets/Scenes/prev`, 테스트 fixture | GUID·문자열 경로·import·생성기·제품 프로필 |
| 회귀·제품 구성 | PlayableGameSmokeRunner, REmindBaselineChecks, RuntimeProductBuilds, Play/Chart 프로필 | 위 변경과 동일한 원본에서 검사·빌드한 근거 |
| 문서 | PRODUCT/ARCHITECTURE/MIGRATION, 현행 계약, 보관 기록, ROADMAP/TASKS | 현행·목표·과거 기록 구분, 검증 범위와 다음 작업 |

위 묶음은 최신 커밋을 검수할 책임 범위다. 후속 작업에서 서로 같은 파일을
공유하는 변경은 통합 순서를 맞춘다. 특히 AppRoot·Bootstrap·smoke는 설정과 전환
양쪽이 수정하므로 동시 편집 대상으로 나누지 않는다.

### 바로 다음 작업의 상태

- **A1 경로·대상 고정:** 미리보기 경로와 DemoPlay fixture 역할을 정리하고 격리
  복사본의 해시를 확인했다. 삭제 이미지의 시각적 대체 의도는 별도 검수 대상이다.
- **A2 자동 회귀 실행:** 고정 복사본에서 EditMode 114/114와 두 곡 smoke가 통과했다.
  Unity Editor Search 시작 색인 예외가 반복되며 느린 로드·실패/중단·물리 입력 검수는 남았다.
- **A3 고정본 빌드 완료:** 같은 고정본에서 Game/ChartMaker Windows 빌드와 제품별
  DLL 경계를 확인했다. 이후 추가된 능력·정산 코드는 별도 기준선으로 검사한다.
- **D1 준비 가능:** 출시 필수 메뉴/진행, 수동 Test Play, 설정·포커스·지원 환경을
  결정할 목록은 PRODUCT에 있다. 기획 결정 없이 구현 범위를 임의로 확장하지 않는다.
- **B/C 준비 가능, 수동 수용 대기:** 실제 입력·청음·제작 검수 절차와 복합 채보를
  준비하고 A3 이후 같은 빌드로 확인한다. E2 측정 조건도 D1과 함께 정한다.

세부 선행 조건·완료 기준은 [ROADMAP.md](ROADMAP.md)의 A~F를 사용한다.

### 통합 기준선 실행 기록 — 2026-09-30

- A1의 미리보기 씬·생성기·문서 경로를 실제 `prev/CrystalPreview.unity`로 맞췄다.
  Tests의 DemoPlay fixture와 `prev` 보관본은 줄바꿈을 제외하면 같은 내용이며 GUID는
  다르다. 두 제품 프로필에는 어느 쪽도 포함되지 않는다.
- `Logs/IntegrationBaseline/20260930-0948/`에 Unity 원본 1,560개 파일과 격리
  복사본의 SHA-256 manifest를 남겼다. 복사 직후 경로·크기·해시 차이는 0개다.
  이후 다른 담당의 작업과 이 문서 갱신은 그 시점의 manifest에 포함되지 않는다.
- 과거 SettingsOverlay 격리 복사본의 PlayMode smoke 로그 2개에서 시작·통과 표시를
  직접 확인했다. 현재와 복사본의 관련 파일 8개 해시는 일치하지만 실행 당시 전체
  의존 파일 manifest는 없으므로 최신 A2 통과로 승계하지 않는다. 로그·해시 대조는
  같은 기준선 폴더의 `historical-settings/`에 보존했다.
- `dotnet build remind.slnx -m:1 --verbosity quiet`는 경고 0, 오류 0으로 통과했다.
  Unity EditMode와 두 제품 빌드는 Editor 라이선스 부재로 실행 전 종료 코드 198을
  반환했다. 이번 실행의 테스트 XML과 새 제품 바이너리는 없다. A2/A3는 미완료다.
  명령·로그 경로와 정적 검사의 범위는 같은 폴더의 `report.md`에 기록했다.

### 통합 기준선 재실행 — 2026-09-30

승인된 실행에서 Unity Personal 사용 권한이 확인되어 고정 복사본의 EditMode
**114/114**, 두 곡 smoke 2회, Play·Chart 독립 빌드를 완료했다. 두 smoke의
`PASSED`와 별개로 Unity Editor Search 색인 예외가 반복됐다. 자동 검사 밖의 일반
전환 느린 로드와 실패/중단, 화면·청음·물리 입력은 검증하지 않았다.
Game에는 ChartMaker DLL이, ChartMaker에는 Gameplay DLL이 없고 프로필에는
Tests/`prev` 씬이 없다. 대상 1,562개 파일 manifest, XML, smoke·빌드 로그,
제품 208/184개 파일 manifest와 Unity가 갱신한 설정 5개 이력은
`Logs/IntegrationBaseline/20260930-A2A3/report.md`에 연결했다.

### 캐릭터 능력·정산·성능 확장 검토 — 2026-09-30

사용자가 제시한 능력 구성을 기존 작업 트리의 D1/D2와 E2로 나누었다.
아래 표를 작성한 시점에는 코드 경계 조사와 계획 문서 작성까지였다. 이후의 예시
능력·정산 계약 구현과 Unity 결과는 바로 아래 실행 기록으로 구분한다.

| 영역 | 현재 확인한 경계 | 후속 작업 |
| --- | --- | --- |
| 시작 능력·게이지 | Game의 `GameRule`/`IRuleModifier`에 최대 HP·체력 증감 등 보정점이 있다. 게이지 enum만으로 규칙이 바뀌지 않으며 최대 HP 증가도 기본 초기 HP를 늘리지 않는다. | D1에서 중첩·충돌·최대/초기 HP 정책을 결정하고 D2a에서 장착·곡·월드·전체 게이지 규칙을 세션에 고정 |
| 조건부 능력 | `RuleContext`에 체력·콤보·노트 종류·평가 시각이 있으나 현재 Fever/MissGuard는 false다. 횟수·쿨다운 상태와 명시적 발동 경계는 추가 필요하다. | D2b에서 후보 조회와 결과 확정/소비를 분리. 방어→체력/콤보, 콤보 갱신→회복, 실패 확정 전 생존 순서 검증 |
| 판정 경로 차이 | Long Scratch Mid/End는 별도 판정이며 자동 Miss는 공용 세션이 직접 만든다. modifier 조회는 후보 탐색·실패 조건 검사에서 반복될 수 있다. | 일반 판정 modifier만 연결해 완료로 보지 않음. 자동 Miss·Long 구간과 반복 조회의 1회 발동 정책을 D2b에서 검증 |
| 보상·월드 | `MemoryFragmentCount`는 클리어한 곡·난이도 기록 수이며 임의 배수를 저장하는 잔액 모델이 아니다. 캐릭터 보유/장착·월드 진행은 Game 책임이다. | D1에서 지급 자격·잔액·반올림·초과 진행 정책 결정. D2c에서 순수 정산 계산과 저장 적용을 분리하고 한 판의 변경을 정확히 한 번 반영 |
| 판정 탐색 비용 | 입력 후보·다음 자동 시각·자동 처리 대상이 전체 노트 목록을 순회한다. E2a 순수 Core 반복 측정에서 밀집 2,000노트 순회 17,028,000항목을 기록했다. Unity Player 병목은 아직 측정하지 않았다. | D2 통합 뒤 기준선 갱신→E2b 레인/커서/활성 Long·deadline 관리→E2c 의미 동등성 회귀·재측정→E2d 표시·곡 선택·HUD 개선 |

#### 캐릭터 예시 계약 검증 — 2026-09-30

Game 전용 신규 파일에 능력 종류 네 개를 정의했다. 월드 진행 +20%와 보상 +50%만
시작 snapshot과 순수 decimal 계산에 연결했고, 나머지 두 종류는 의미·값을 정하지
않은 자리다. 이 1,577개 파일 검사 당시 예시는 Hard 게이지 종류만 요구했고
실제 Hard 규칙 자산, 최대/초기 HP·실패 정책은 아직 없었다. 종료 자격, 실제 지급,
중복 방지, 월드 진행 저장은 아직 연결하지 않았다.
별도 1,577개 파일 고정본의 Unity EditMode는 **122/122 통과**했다. 기존 114개에
신규 능력·정산 테스트 8개가 추가됐으며 실패·건너뜀은 0개다. XML·로그·해시는
`Logs/IntegrationBaseline/20260930-abilities/report.md`에 기록했다.

#### D2a 시작 조건·Hard 세션 통합 검증 — 2026-09-30

선택 API가 캐릭터 정의와 전체 게이지 규칙을 함께 받으며, Game 시작 때 채보 ID와
규칙을 검증하고 독립 복사본을 세션에 적용한다. 시작값은 `GameAttemptStartSnapshot`에
복사되어 Result까지 전달된다. Pause/Resume은 같은 시도와 HP를 유지하고,
성공한 Retry는 새 시도와 선택된 규칙을 적용한다. 거부된 시작/Retry는 기존
재생·규칙을 보존하며 Game의 오류 패널 또는 재생 중 안내로 이유를 표시한다.
Auto Play를 시작 뒤 사용했다가 꺼도 그 시도는 기록·진행·첫 클리어 보상에서
제외한다. 개발용 Hard 규칙은 최대/초기 HP 100, Perfect/Great +1, Good -5,
Miss -20, 클리어 HP 1, HP 0 즉시 실패/계속 불가로 동작했다.

실행 시점 최종 격리본은 1,587개 대상 파일 해시가 원본과 일치했다. 런타임·테스트 파일이
같은 직전 본에서 EditMode **130/130**, 기존 두 곡 Normal smoke가 통과했고,
최종 본의 `RunWithHard`도 종료 코드 0으로 통과했다. 같은 최종 본의 Game Windows
빌드는 Unity BuildReport `Success`, 출력 208개 파일이며 Gameplay DLL만 포함하고
ChartMaker DLL은 제외했다. 이전 독립 ChartMaker 빌드 이후 ChartMaker/Shared/
assembly·빌드 프로필에는 변경이 없어 해당 빌드는 재실행하지 않았다.
Editor Search 시작 예외와 스모크의 강제 시간 진행 로그는 남아 있다. 실행·해시·
로그·자동 종료 누락에 따른 배치 Editor 정리는
`Logs/IntegrationBaseline/20260930-D2a-r4/report.md`에 기록했다.

이는 D2a의 **선택 입력·게이지/시도 고정 경계**를 검증한 범위다. 캐릭터 장착의
정식 UI와 월드 대상 고정, 조건부 발동·횟수·수명, 종료 자격과 실제 지급·중복
방지·저장 이행, 최종 Hard 밸런스는 완료로 계산하지 않는다. 실제 화면·청음·
물리 입력과 빌드 실행도 별도 검수 대상이다.

#### 통합 경계 재검증 — 2026-10-01

세 가지 회귀를 수정·검증했다. Hard의 동일 시각 자동 Miss 뒤 회복 판정은 종료
실패를 되돌리지 않는다. Game 재생은 음원 준비와 화면 전환 종료를 모두 기다린다.
실행 중 Effect 실패는 오류 화면과 Music Select 복귀로 이어지며 결과·저장을
만들지 않는다. 실행 중 Effect/판정 컴포넌트의 독립 비활성화도 같은 실패 경계로
확인했다. 실제 Bootstrap/Character 오버레이 경로와 Game 오류 글꼴 참조를 함께
검사했다. 격리 복사본의 사전 회귀는 135개 중 해당 3개 실패, 수정 후 EditMode는
145/145 통과했다. 최신 씬·스모크 러너를 덧씌운 PlayMode Normal, Hard, Effect
실패, 컴포넌트 비활성화 경로와 Game Windows 빌드가 통과했다. ChartMaker 독립
빌드는 해당 Game 씬 수정 전의 동일 Shared/ChartMaker 코드로 성공했다. 두 빌드에서
상대 제품 DLL은 제외됐다. 산출물과 적용 시점 차이는
`Logs/IntegrationBaseline/20261001-boundary/report.md`에 기록했다. Unity Editor
Search 시작 예외와 Character 장식 글리프 경고는 남아 있고, 실제 Player 실행·
화면·청음·물리 입력은 검수하지 않았다.

#### 기본 캐릭터 NON 실제 시작 흐름 — 2026-10-01

Game 전용 `CharacterCatalog`/NON 정의와 기본 게이지 시작 0/최대 100을 연결했다.
`LocalPlayerDataStore` v2는 기본 보유·장착, v1 곡 기록/즐겨찾기 이행, 잘못된 장착
ID 복구와 저장 실패 롤백을 다룬다. Home의 Character 오버레이에서 실제 카드
미리보기·취소·BEGIN 장착을 거쳐 Music Select Play→Game 시작 snapshot→Result의
NON ID/정의 버전/raw stat·게이지 값을 확인했다. 격리본 전체 EditMode **158/158**,
NON Normal 스모크와 기존 Hard/Effect 오류/컴포넌트 비활성화 스모크, Game·
ChartMaker Windows 독립 빌드가 통과했다. 두 제품의 상대 DLL은 제외됐다.
NON 월드/통상/히든 raw 50, basis 50, 스킬·성장 없음은 중립 캐릭터의 조정 가능한
개발값이며 네 번째 stat은 미정이다. 실제 보상·월드/히든 진행 지급과 중복 방지
정산은 아직 연결하지 않았다. PlayMode는 저장소를 다시 읽어 장착을 확인했지만
**앱을 종료 후 재실행하는 검증은 하지 않았다.** 수동 화면·청음·물리 입력,
글리프와 stat 바의 척도 표현도 남는다. 명령·manifest·로그·Builder 적용 범위는
`Logs/IntegrationBaseline/20261001-non/report.md`에 있다.

#### E2a 판정 비용 기준선 — 2026-09-30

순수 ChartCore 판정 재생을 간섭 프로세스 없는 조건에서 두 번 측정했다. 밀집 2,000노트
전체 재생 중앙값은 각각 68.915ms/66.098ms, 전체 순회는 17,028,000항목,
측정 구간의 현재 스레드 할당은 0B다. 이전 기준선↔첫 통제 실행, 첫 실행↔둘째 실행의
입력·판정 파일은 각 10개씩 바이트 단위로 일치했다. 조건·다른 채보 결과·한계와
로그 경로는 `Tools/Performance/README.md`에 둔다. 이 값은 전체 재생 시간이며
Unity Player의 프레임 시간이나 최적화 전후 개선율이 아니다. D2 통합 후 비교
기준선을 갱신해 E2b 탐색 개선과 E2c 동등성 검증으로 이어간다.

정책 미결정 목록과 D2a~D2d/E2a~E2d의 완료 기준은
[ROADMAP.md](ROADMAP.md#d1에서-결정할-캐릭터-능력정산-정책)에 둔다.
이전 Hard/+20%/+30%는 설명용 수치였고, 현재의 Hard 요구·월드 +20%·보상 +50%도
제품 적용 전 테스트 예시다. 재시도 시 조건 재선택,
원판정/최종 판정 기준, 효과 만료와 같은 시각 이벤트 순서도 D1에서 결정한다.
`EffectRunner`는 채보 시간표 책임을 유지한다. 두 제품에서 동일한 의미가 필요한 순수
규칙만 Shared 후보로 검토하며 ChartMaker가 Game의 캐릭터·사용자 저장에 의존하지 않게 한다.
능력 담당과 최적화 담당은 같은 판정 핵심 파일을 동시 편집하지 않는다. 초기 계측·회귀
설계는 병행하되 D2a~D2d 통합·회귀 후 갱신한 기준선을 E2b 담당에게 인계한다.

## 이전 현황 검토 — 2026-09-29

기준 커밋은 `a5f6026`이며 그 이후의 로컬 변경을 포함해 조사했다.
현재 평가는 **핵심 제작→Game 실행 경로와 기본 사용자 기능을 구현했고,
최신 UI/전환 통합 및 실제 사용 검수를 진행해야 하는 상태**다.
전체 제품 완료율을 테스트 개수나 연결된 메뉴 수로 환산하지 않는다.

| 영역 | 코드에서 확인한 상태 | 남은 확인/작업 |
| --- | --- | --- |
| Shared / 제품 분리 | 공용 컴파일·시간·판정·Effect와 별도 assembly, Play/Chart Build Profile | 최신 변경과 두 제품 빌드의 검증 대상 일치 확인 |
| ChartMaker / 콘텐츠 | 단일 `.rd` 저장, 복구·Preview·패키지 출력, 복합 채보 자동 검사 | 실제 제작 UI와 Game 화면/청음 대조, 수동 Test Play 요구 확정 |
| 판정 | 일반/Start ±50ms Perfect·±100ms Good, Mid ±100ms·End ±75ms Perfect | 수치 재결정이 아니라 실제 입력·표시·청음 검수 |
| 결과 / 진행 | 최고 기록·즐겨찾기·횟수·클리어·최고 콤보, 첫 클리어 기억 조각 | 반복 플레이·재실행 검수, 추가 진행·서사 정책 |
| 설정 | AppRoot 영속 모달, 저장 형식 v2/v1 이행, 음량·판정 보정·10레인 키 설정 | 물리 키·오디오·화면 검수; Voice 소스와 빈 카테고리는 미완성 |
| Bootstrap / 전환 | 일반 Intro/Loop/Outro와 곡 선택 전용 흰 결정 연출 | 최신 전환 회귀 및 실패/중단 경계 검수; 시작 백분율은 시간 기반 연출 |
| 최종 제품 범위 | 두 곡 테스트 콘텐츠와 일부 임시 메뉴 | 정식 콘텐츠, 메뉴별 출시 범위, 성능·배포 환경 검수 |

2026-09-29 검토에서 `dotnet build remind.slnx --verbosity quiet`를 실행해 **경고 0, 오류 0**을
확인했다. 먼저 수행한 `--no-restore`는 Temp의 테스트 프로젝트 복원 산출물 부재로
실패했고, 일반 빌드가 복원 후 통과했다. 코드 수정으로 오류를 숨기지 않았다.
Unity Test Runner·PlayMode·제품 빌드·수동 조작은 해당 검토에서 재실행하지 않았다.
아래 Verified의 114개 통과 등은 기존 작업의 검증 기록이며, 해당 조사에서는 그 실행의
XML/로그 원본과 최신 변경 전체의 일치까지 확인하지 않았다. 다음 A 작업에서 연결한다.

이전 제안의 **실패 테스트 4개 복구, 복합 채보 검사, 판정 창 확정, 설정·기본 보상,
Build Profile 추가는 이미 반영됐다.** 이를 신규 구현으로 중복 배정하지 않는다.
다만 최신 수정에 영향받는 검사는 다시 실행한다.

현재 미커밋 변경은 설정 모달/오디오, Bootstrap/씬 전환/결정 아트,
DemoPlay의 테스트 fixture 이동, 이에 따른 프로필·회귀 검사·문서로 묶는다.
사용자의 씬·아트 변경을 보존하고 같은 파일의 동시 수정을 피한다.
장기 작업 ID·선행 조건·완료 기준은 [ROADMAP.md의 실행 작업 트리](ROADMAP.md#실행-작업-트리)를 따른다.

## Current

- **중앙 Floor/FloorLong EditMode 통합·독립 빌드 확인, 수동 검수 남음 (2026-10-11).** 새 Floor/Floor Long
  메뉴는 중앙 `CenterTap`/`CenterHold`를 배치한다. 기존 v1 좌우 노트는 무변환 읽기·편집·저장을
  유지한다. `.rd` v2 `holdStart`/`holdEnd`와 Runtime v2의 Start/End 두 점을 연결했으며
  미완성·순서 오류·단타와 롱 시작의 같은 위치/시각을 거부한다. 롱 도중/End의 단타는 허용한다.
  새 Start Down과 입력 합집합 유지, 같은 timestamp 키 교체, End 자동 1회 점수 확정을
  공용 판정 세션에 추가했다. 양수 시간의 해제 유예·재합류·tick은 없으며 Start 등급을 보존한다.
  기존 Floor Mesh·재질로 중앙 단타·끝점·구간을 만들고 공용 `FloorNoteGeometry`를 사용한다.
- **이번 Floor 최종 검증 범위:** 독립 검토에서 확인한 Maker 롱 끝점 배율 갱신 누락을 수정한 뒤
  [전체 EditMode](../../Logs/IntegrationBaseline/20261011-center-floor/editmode-full-after-review.xml)
  **413/413**이 통과했다. [집중 실행](../../Logs/IntegrationBaseline/20261011-center-floor/editmode-focused-final.xml)의
  제품 소스 검사는 **149/149** 통과했으나 별도 씬 probe를 포함한 실행 전체는 **151건 중 150통과·1실패**다.
  Floor가 SpriteRenderer/Collider2D를 가진다는 probe의 잘못된 가정이 원인이며 제품 소스 실패가 아니다.
  MeshRenderer 계약에 맞춘 [수정 씬 probe](../../Logs/IntegrationBaseline/20261011-center-floor/editmode-scene-probes.xml)는
  **2/2** 통과했다. 사전 순수 C# 128/128 및 집중 횟수를 전체 413개에 중복 합산하지 않는다.
- Maker 검사는 실제 배치·단타/롱 공존·Undo/Redo·저장/재열기·구간 geometry를 실행했다.
  [Game 표시 생성 probe](../../Logs/IntegrationBaseline/20261011-center-floor/editmode-game-view-probe.xml)
  **2/2**는 v2 export→Prepare→`BuildPreparedChartViews` 경로의 중앙 X·끝점·구간 길이·노트 등록과
  Game 씬 연결을 검사했다. 이 probe의 최초 SharedPresentation 참조 누락 컴파일 오류는 probe만
  수정한 뒤 통과했다. 별도 probe는 제품 소스에 포함되지 않으며 실제 곡 전체 플레이를 증명하지 않는다.
- [Game 빌드 로그](../../Logs/IntegrationBaseline/20261011-center-floor/game-build.log)와
  [ChartMaker 빌드 로그](../../Logs/IntegrationBaseline/20261011-center-floor/chartmaker-build.log)는 모두 Success다.
  Game은 Gameplay DLL을 포함하고 ChartMaker DLL을 제외하며, ChartMaker는 반대로 구성된다.
- **Floor snapshot 경계:** [source manifest](../../Logs/IntegrationBaseline/20261011-center-floor/source-manifest.json)의
  1,981파일 고정본을 사용했다. 격리 Unity가 설정 5개(`PC_RPAsset.asset`,
  `UniversalRenderPipelineGlobalSettings.asset`, `DefaultVolumeProfile.asset`, `ProjectSettings.asset`,
  `UnityConnectSettings.asset`)와 폰트 2개(`NanumMyeongjo SDF.asset`, `LiberationSans SDF - Fallback.asset`)를
  재직렬화했으며 원본에는 복사하지 않았다. 이번 네 문서의 검증 후 갱신은 실행 manifest의 문서
  해시와 다르므로 원본 전체와 바이트 단위로 동일한 빌드로 기록하지 않는다. 실제 카메라 픽셀·
  물리 입력·곡 전체 재생·청음·최종 외관 승인은 미검수다. 상세 범위와 로그는
  [Floor 통합 보고서](../../Logs/IntegrationBaseline/20261011-center-floor/README.md)를 따른다.
- **현재 Knob 제작·외형 연결의 집중 통합 검사·독립 빌드 완료, 수동 검수 남음 (2026-10-11).**
  기존 v1 좌우 채보와 Main/Air는 무변환 보존하고, 당시 새 CenterTap/Knob이 있는 채보만
  v2로 저장한다. 공용 위치 추적 계약, Game/Maker RibbonMesh와 Start/Middle 아이콘 편집을
  연결했다. Game/Maker 모두 `Assets/Art/Rendering/KnobDesignRibbon.mat`을 참조하며
  별도 이동 cursor나 방향 화살표는 생성하지 않는다. 최신 실행 근거는
  [2026-10-11 통합 보고서](../../Logs/IntegrationBaseline/20261011-knob-integration/README.md)에 둔다.
- **2026-10-11 검증 범위:** 집중 `editmode-focused-final.xml` 89/89, Pause/Retry/실패 수명
  `editmode-lifecycle.xml` 15/15, 격리 전용 최신 계약 probe `latest-contract-probe-final.xml` 3/3이
  통과했다. 저장·재열기·Linear/Sin/Cos·Second Point Step, Maker Preview와 Game 패키지의
  지점·판정 타깃·표본 경로 동등성, 두 씬의 Material 참조·cursor 부재, 실제 Game 표시 생성과
  중복 없는 재생성을 검사했다. 이 결과는 전체 suite 실행으로 해석하지 않는다.
- 같은 증거 폴더의 `game-build.log`와 `chartmaker-build.log` 모두 빌드 Success·종료 0이다.
  Game은 Gameplay DLL을 포함하고 ChartMaker DLL을 제외하며, ChartMaker는 반대로 구성된다.
  `game-knob-render.png`는 격리 Game 씬 Main Camera의 1280×720 대표 경로 렌더이며
  연결한 Material의 금색 경로 표시를 확인했다. 실제 곡 플레이나 최종 외관 승인 기록은 아니다.
- **검증 snapshot 경계:** 최종 원본 대조에서 `source-manifest.json`의 1,954파일이 일치했다.
  제품 코드·Game/Maker 씬·공유 Material은 해당 snapshot과 일치하지만 격리 Unity가 설정 5개
  (`PC_RPAsset.asset`, `UniversalRenderPipelineGlobalSettings.asset`, `DefaultVolumeProfile.asset`,
  `ProjectSettings.asset`, `UnityConnectSettings.asset`)를 자동 재직렬화한 뒤 빌드했다.
  원본 settings까지 byte 단위로 완전히 일치한 빌드로 기록하지 않는다. 이번 문서 마무리는 검증 후 수정이다.
  전체 suite, 실제 곡 완주·물리 키·청음·Pause/Retry UI·최종 Ribbon 외관 승인은 미검수다.
- Space 보조 입력은 기본 OFF다. ON이면 Shift와 Space 모두 중앙 Floor/FloorLong을 처리하고,
  노브는 논리 L/R 입력으로 위치를 조작한다. 일반 시작은 시작값으로 위치를 지정하되
  유효한 시작 전 Step 이동이 있으면 그 위치를 유지한다. 이후 입력이나 다음 시작 전까지
  위치를 유지한다. Knob은 시작 새 Down/종료 Up을 요구하지 않는다.
  설정은 Home→Settings→Controls의 Space Tap에서 바꾸며 다음 플레이부터 적용한다.
  Space가 다른 레인에 할당돼 있으면 ON을 거부한다.
- v2는 기존 9열 `notes`를 유지하고 `centerNotes`에 절대 정수 `position`,
  `kind`(`tap`/`holdStart`/`holdEnd`/`knobStart`/`knobMiddle`)를 둔다. Floor는 중앙 고정이며
  Knob은 `x`(-1~1)를 사용한다.
  Knob 노드의 outgoing `curve`는 linear/sin/cos이며 생략하면 linear다. Start 없는 Middle은
  아이콘만 표시하고, 마지막 Middle의 실행용 End는 adapter가 만든다. 같은 줄의
  Second Point는 `second: true`로 저장하고 실행용 Step으로 연결한다. 기존 Mid/End 및
  incoming Step은 읽기 호환을 유지한다. [ChartFormat.md](ChartFormat.md) 18.3절을 따른다.
- 논리 위치 ±2.5, 속도 5 units/s, 공간 판정·보정 ±0.25, 체크 간격 100ms를 적용한다.
  사선은 범위 안에서 올바른 키를 유지하면 추적하고, 해제하면 위치를 유지한다.
  양키는 수동/사선 추적 중립이며 정상 세로 구간은 어느 키로도 이탈하지 않는다.
  목표와 위치가 0으로 일치하는 무입력도 정상이다. 정상 시작·추적·예약은 Perfect+,
  실패는 Miss다. 이전 150ms/50ms 유예는 재사용하지 않고 기존 Tap 네 등급 창은 유지한다.
- Step의 새 방향 Down ±80ms는 목적지 X로 즉시 이동하며 Floor/FloorLong Start보다 먼저 소비한다.
  조기 입력은 직전 구간의 남은 판정만 원래 timestamp에 Perfect+로 예약한다.
  과거 Miss 복구·다음 구간 일괄 보상·입력 순간의 추가 점수는 없으며 늦은 입력은 이후 정렬만 바꾼다.
  예약은 해당 Knob의 직전 구간만 대상으로 한다. 시작 전 snap으로 진행 중인 다른
  Knob을 벗어나면 그 Knob은 Miss가 될 수 있고 다른 Knob에 성공 보정을 전파하지 않는다.
- Maker의 Knob 버튼과 Edit 메뉴에서 Start/Middle 아이콘을 배치한다. Tab은 다음 구간
  Linear → Sin → Cos, Shift+Tab은 Start ↔ Middle을 전환한다. 선택한 노드가 없으면
  현재 배치 모드를 바꾼다. `Insert Knob Point`와 X Snap은 유지하고 End/Finish/Vertical/Step
  선택 메뉴는 제공하지 않는다. Ribbon UV는 전체 길이 0~1이며 새 타일링 정책은 적용하지 않았다.
- **2026-10-08 위치 추적 검증 기록:** `Logs/IntegrationBaseline/20261008-knob-position/`의
  `editmode-focused-prestart.xml` 87/87, `editmode-full-prestart.xml` 316/316가 통과했다.
  전체에는 집중 검사와 격리용 probe 4개(시작 전 입력 1·Maker 경로 1·Game 표시 2)가 포함된다.
  별도 재실행한 `game-scene-probe-prestart-3.xml` 2/2와 Maker probe 1/1을 중복 합산하지 않는다.
  당시 Game은 실제 PlayerKnobX cursor/Ribbon·PlayerKnobNoteId 소유 경로, Maker는 공용
  TargetX·ScrollMap 경계·Vertical/Step ribbon을 검사했다. 순수 Core 79개는 Unity 검사와 별도다.
  이전 `editmode-focused.xml` 76/76·`editmode-full.xml` 304/304와 순수 Core 71개는 수정 전 기록이다.
- 같은 폴더의 `game-build-prestart.log`, `chartmaker-build-prestart.log`에서 빌드 Success와 정상 batchmode
  종료를 확인했다. 대상은 고정 검증본이며 최신 원본 전체의 검증으로 해석하지 않는다.
  Game 씬 SHA-256은 `67011662207382758AC65641CA92B7AC1069722F36580A44E6307B0822DA407B`다.
  당시 사용자 후속 Game 씬 편집으로 10/08 기록은 당시 원본 씬 전체의 빌드 근거가 아니었다.
  최신 snapshot의 빌드·설정 차이 범위는 위 10/11 기록을 따른다.
  두 제품에 상대 제품 DLL은 없다. 동기화 목록 143개에서 후속 문서 4개·Game 씬 1개와
  격리 importer가 재직렬화한 폰트 2개의 차이를 구분했고 코드·규칙·Maker·표시 source는 일치한다.
- **수정·재검증 완료 경계:** 추가 `prestart-step-probe.xml`의 이전 결과는 0/1이다.
  Knob 시작 100ms·Step 150ms의 Down 70ms(Step -80ms)를 거부해 Miss가 발생했다.
  사용자는 시작 전에도 ±80ms 양끝을 포함해 허용하는 것으로 확정했다. 예제는 70ms에
  목적지로 이동하고 100ms에도 위치를 유지하며 미확정 이전 구간 Start/tick을 원래 시각에
  Perfect+로 확정하도록 예약한다. 유효한 조기 입력이 없는 일반 시작은 시작값을 지정한다.
  Core·표시 수정 후 위 87/316 검사와 두 제품 빌드로 재검증했다. `PlayerKnobNoteId`는
  유효한 조기 입력부터 소유 Knob을 지정하고 Reset 시 null로 돌아가며 당시 Game cursor가 사용했다.
  현재는 논리 상태를 유지하되 별도 이동 cursor를 생성하지 않는다.
  중간 실패 로그도 보존한다. `game-scene-probe-prestart-2.xml`의 실패는
  씬에 직렬화된 userOffsetMs=-50과 합성 chart time을 혼용한 검사 설정 문제다. probe에서
  보정을 0으로 명시한 `game-scene-probe-prestart-3.xml`이 통과했으며 제품 결함으로 분류하지 않는다.
- **아래 증거는 이전 방향 Hold 모델의 검사 기록이다. 새 위치 추적 규칙의 완료 근거가 아니다.**
  `Logs/IntegrationBaseline/20261008-center-knob/`에 당시 자동 검증 근거를 보존한다.
  `editmode-focused-4.xml`은 64/64, `editmode-full.xml`은 299/299 통과했다.
  전체 299개에 집중 검사가 포함되므로 두 수를 합산하지 않는다. Maker 저장·재열기·
  컴파일·패키지·Preview 자동 큐 동등성과 Game 입력→점수/클리어·Hard·판정 창을
  각 검사 경계에서 확인했다.
- `game-build-current.log`, `chartmaker-build.log` 모두 `Build Finished, Result: Success.`다.
  격리 검증 복사본의 `Logs/ProductBuilds/Game`에는 Gameplay DLL만,
  `Logs/ProductBuilds/ChartMaker`에는 ChartMaker DLL만 있으며 상대 제품 DLL은 없다.
  검증 복사본은 `Logs/IntegrationBaseline/20261006-cleanup-after/isolated/`를 재사용했고,
  이번 원본 동기화 목록은 위 증거 폴더의 `sync-manifest.tsv`에 기록했다. 목록 139개 중
  코드·씬·프리팹은 당시 원본과 일치했다. 검증 중 바뀐 Game 씬·Tap 프리팹을 다시 동기화해
  Game 빌드와 씬 probe를 재실행한 당시 결과다. 문서 4개의 후속 편집과 격리 복사본의
  TMP 폰트 2개 importer 재직렬화 차이는 코드 검증 대상 차이와 구분한다.
- `game-scene-probe-current.xml` 1/1은 실제 `Game.unity`를 로드하고 v2 패키지를
  `GameplayChartPreparation.Prepare`→`DemoPlayController.BuildPreparedChartViews`에
  전달해 CenterTap X=0, Knob LineRenderer와 cursor 생성을 확인했다. EditMode의 기존
  오브젝트 Destroy 제약을 피하려고 격리된 빈 noteField를 사용했으므로 실제 런타임
  Cleanup/Retry 성공의 근거로 사용하지 않는다.
- 남은 검수는 단일 PlayMode에서 Maker→Game 전체 세션, 실제 메뉴·화면·물리 입력·
  청음·Pause/Retry 실플레이, 개발값의 밸런스와 사용자 새 아트다. 개별 자동 검사와
  빌드 성공을 이 수동 검수의 완료로 승계하지 않는다.
- `Result` 씬은 참고 레이아웃에 맞춰 좌측 곡 정보·선택 난이도 1개, 중앙 랭크,
  우측 점수·정확도·최대 콤보·클리어 상태와 실제 판정 4종, 하단 기록·메뉴로
  배치했다. 타이밍 그래프와 별자리 시각화는 데이터 없는 임시 영역이다.
  `ResultCanvas/04_Rank/RankModelAnchor`의 `RankModelPlaceholder`는 글자 없는
  기존 장식이다. 차후 placeholder를 끄고 해당 anchor에 3D 랭크 모델과 Idle
  애니메이션을 연결한다. 이번 배치에는 기존 이미지·uGUI만 사용했다.
  실제 결과·기록·첫 클리어 보상과 `RETRY`·`MUSIC SELECT` 동작은 유지하고,
  미구현 `NEXT`는 비활성 표시한다. [Result 통합 기록](../../Logs/IntegrationBaseline/20261011-result-layout/README.md)에
  1920×1080 격리 카메라의 정상 결과·결과 없음 화면 검수와 Presenter EditMode
  테스트 2/2 통과를 기록했다. 실제 버튼 클릭과 Game→Result 전체 동선은 이번에 실행하지 않았다.
- Game 완주·실패 시 세션에서 점수, 랭크, 판정 수, 최대 콤보를 결과 요약으로
  확정해 Result 씬으로 전달한다. Result는 곡 카탈로그의 제목·아티스트·재킷·
  난이도와 함께 이 값을 표시한다. 정확도는 최대 점수 대비 점수 비율로 표시한다.
  신기록은 로컬 최고 점수 갱신 시 표시한다. 기억 영역에는 저장된 플레이 기록을
  표시한다. 첫 클리어 보상은 표시하며 곡별 서사 문구는 데이터가 없어 숨긴다.
- 곡 데이터에 `musicVolumeMultiplier`를 추가했다. `0`~`2`를 검증하고
  `1`을 AudioSource 볼륨 `0.5`로 해석한다. Music Select의 미리듣기는
  구간 끝에서 페이드아웃한 뒤 시작점에서 페이드인하며, ChartMaker가 곡
  데이터로 음원을 열 때도 같은 볼륨을 쓴다. Game은 선택한 곡의 볼륨을 같은
  `data.json`에서 읽는다. Unity 청음 확인은 남아 있다.
- `Data/Music/i`와 `designant`의 음원·재킷·채보 파일을 곡 폴더
  바로 아래로 정리했다. `data.json` 형식 버전 1은 `audio.mp3`, `art.jpg`,
  `<difficultyId>.rd`를 기본 파일명으로 사용한다. 채보는 전용 재킷 파일명을
  선택적으로 소유하며 기본 `<difficultyId>.jpg`가 없으면 공통 재킷을 쓴다.
  ChartMaker 저장·재열기 및 Music Catalog의 난이도별 재킷 연결을 수정했다.
  자동 저장·재열기 검사는 통과했고 실제 UI 화면 확인은 남아 있다.
- Game 전용 `Bootstrap` 씬과 하이어라키의 `AppRoot`를 추가하고 Game 빌드의
  첫 씬으로 지정했다. 루트는 Home 진입, 곡/난이도 선택, 결과 요약의 1회 전달을 맡는다.
  Bootstrap→Home을 포함한 일반 씬 이동에는 투명 결정 오버레이의 1초 Intro,
  Intro 시작 0.25초 뒤 씬 로드 요청,
  로딩 중 0.8초 반복 Loop, 1초 Outro와 어두운 덮개를 사용한다. 로딩이 빠르면
  Loop를 생략해 기본 전환은 2초다. Bootstrap의 배경 이미지 없는 UI 계층은
  HomeUI/ResultUI 장식을 재사용해 로고·문구·진행 표시를 보여준다.
  자동 진입을 끄고 씬 전용 컨트롤러가 로딩 완료 후 새 키·클릭·터치·게임패드
  버튼 입력을 받으면 `CompleteBootstrapLoading()`을 호출한다.
  Music Select→Game에만 별도의 흰 결정 연출을 사용한다. 실행 패키지와 재생
  세션은 Game 씬이 소유한다.
- `Assets/Data/Music/i`를 `data.json` 형식 버전 1, 음원, 재킷, 단일 채보 파일로
  정리했다. 공용 `SongContentCodec`와 ChartMaker 저장·열기 검증, Music Select
  행의 곡명·아티스트·레벨 읽기를 연결했다. `level: 0`과 `Unknown`은 테스트
  값이므로 정식 콘텐츠 메타데이터를 받으면 교체한다. 파일의 ID·revision·GUID와
  공용 JSON 파서, Unity EditMode 검사를 확인했다.
- Home 메뉴의 씬 배치 버튼에 공통 선택 Scope/Node와 UI 입력 모듈을 연결했다.
  Game의 선택·일시정지·결과·오류 메뉴도 씬의 `GameFlowCanvas`로 옮겼다.
  Home 중앙은 Music으로 바꾸고 Gallery를 ReMind로 교체했다. Story, Music,
  Character, ReMind, Option에는 각각 독립 임시 씬과 Home 복귀를
  연결했다. Music의 샘플 버튼은 Game으로, Game 곡 선택의 Cancel은 Music으로,
  Home의 Exit는 종료로 연결한다.
  이번 UI 변경은 C# 빌드와 씬 YAML 구조를 확인했다. Unity Editor에서
  Home과 Music의 Canvas 표시도 확인했으며 실제 메뉴 입력·씬 전환은 아직
  확인하지 않았다.
- Game의 선택→플레이→일시정지/재개→결과→재시도 흐름을 연결했다.
  현재 `i`와 `designant`는 각 곡의 `.rd`에서 출력한 실행 패키지를 사용한다.
- 플레이 중 ESC로 연 일시정지 메뉴를 다시 ESC로 닫도록 연결했다. UI Cancel과
  게임 입력이 같은 프레임에 들어와도 Pause/Resume이 중복 전환되지 않게 했다.
  두 곡 PlayMode 스모크에서 같은 프레임 차단과 다음 프레임 재개를 확인했고,
  실제 ESC 키 입력도 확인했다.
- Settings를 Bootstrap `AppRoot` Canvas에서 Home 위에 뜨는
  `SettingsOverlay.prefab`으로 옮겼다. Home은 AppRoot를 통해 모달을 열고,
  씬 변경 시 오버레이의 탐색 참조를 정리한다. 이미지의
  Audio 페이지를 마스터/BGM/SFX/Voice 볼륨, 히트 사운드 스타일, 시스템 기본
  출력 장치 링크, 공간 음향, 비활성화·배경 재생 옵션으로 구성했다. Rhythm에는
  판정 보정 -200~+200ms(5ms 단위), Controls에는 10레인 키 변경·초기화를 둔다.
  값은 진행 기록과 분리된 `player-settings-v1.json`의 형식 버전 2에 즉시 저장한다.
  기존 버전 1 데이터는 설정값을 보존해 읽는다. BGM은 미리듣기·Game에,
  마스터는 AudioListener에, SFX/히트 스타일은 판정 효과음에 적용한다.
  Voice 음원은 아직 없으며 나머지 카테고리는 탐색용 자리다. ChartMaker에는
  Game 플레이어 설정을 적용하지 않는다.
- Result의 기존 기억 영역에 곡·난이도별 누적 플레이 횟수, 최고 콤보, 클리어 이력과
  첫 클리어 표시를 연결했다. 실패한 플레이도 횟수에 포함하고 Auto Play는 저장하지
  않는다. `player-progress-v1.json`의 기록만 사용한다. 곡·난이도 첫 클리어마다
  기억 조각 1개를 획득했다. 당시 보유 수량은 클리어 기록에서 계산했으며, 현행 v5는
  이를 소비 가능한 잔액으로 한 번 이행해 저장한다. Result의 보상 칸은 첫 클리어
  시에만 `×1`을 표시한다.
- Game 판정은 공용 `PlayableChartSnapshot`과 `PlayableJudgementSession`을 직접
  사용한다. `NoteData` 변환 경로와 옛 레인 큐는 제거했다.
- Long Scratch Start 양입력, Mid 유지 확인과 양입력 재합류, End 음입력 및
  구간별 점수·콤보·체력 처리를 구현했다. 노트 종류별 시간 창 파일은 만들었으나
  판정 창은 일반/Start ±50ms Perfect, 50ms 밖~100ms Good, Mid ±100ms
  Perfect, End ±75ms Perfect로 확정했다. End 미입력은 +75ms 뒤 Miss다.
  기존 구간 점수에서 Start 입력 등급이 첫 구간에 이어지는 규칙은 유지한다.
- Game과 ChartMaker는 별도 assembly와 별도 Windows 빌드로 유지한다.
- Home의 MUSIC 버튼을 `MusicSelect`로 연결했다. 현재 두 곡 행을 생성하며,
  분류·정렬·즐겨찾기·난이도 선택과 Home 복귀는 저장된
  씬 하이어라키와 버튼 이벤트로 구성했다. 기존 `Music` 임시 씬은 유지하며
  새 화면의 곡 선택·Game 진입·결과 복귀 및 로컬 최고 기록 저장을 연결했다.
  첫 곡 행은 씬의 `Music Track`을 사용한다. `Slot`을 선택 버튼으로 연결하고
  재킷·곡명·아티스트·즐겨찾기 표시를 행 데이터와 연결했다. 곡명과 아티스트의
  넘침 애니메이션도 이 행의 Viewport 하이어라키에 연결했다.
- `MusicSelect`는 배경 그림 없이 Home의 남색·세리프 서체·나침반 장식에 맞춰
  왼쪽 곡 정보, 중앙 폴라로이드형 재킷 카드, 오른쪽 곡 목록을 디자인했다.
  `Stellar Promise`의 재킷 이미지를 별도 에셋으로 넣었다. 난이도 링, 탭 밑줄,
  선택 행 강조와 썸네일은 씬 하이어라키에 배치했다. 곡 선택 시 재킷과 행의
  상태 이미지는 직렬화된 참조로 갱신한다.
  Track 1의 곡명·아티스트에는 넘칠 때만 이동하고 끝에서 페이드 후 처음으로
  돌아오는 TMP 표시 영역을 하이어라키에 연결했다. Unity 화면 동작은 미확인이다.
  ReMind UI PNG 팩의 런타임 스프라이트 44개를 `Assets/Art/UI/ReMindUI`에
  가져왔다. Sprite/9-slice 설정은 `.meta`에 기록했다. MusicSelect의 곡 Slot,
  Favorite 아이콘, 재킷 프레임, 분류 탭, 난이도 링, 시작 버튼에 대응하는
  Sprite를 연결했다.
  그중 상태별 중심이 어긋난 19개 PNG의 픽셀 위치를 보정했다. Unity 화면은 미확인이다.
  씬 YAML 참조와 C# 빌드는 확인했고 실제 화면 입력 확인은 남아 있다.

## 이전 기준선 변경 묶음 (2026-09-28 이력)

아래는 당시의 변경 분류다. 다수는 `a5f6026`에 반영됐으며 현재 미커밋 목록으로 사용하지 않는다.

- 곡 콘텐츠와 카탈로그: `i`·`designant`의 `data.json`, 음원·재킷·`.rd` 경로,
  `rmp/` 실행 패키지, 카탈로그 참조.
- 제작 및 공용 데이터: ChartMaker 저장·재열기·Effect 내장 형식, 공용 곡 데이터와
  채보 변환·검증, 패키지 출력.
- Game 흐름과 로컬 진행: Bootstrap, Music Select, Game, Result 연결,
  판정·세션·결과, 최고 기록·즐겨찾기 저장.
- 화면과 아트: Home·ReMind·Result 등 씬 및 UI 에셋과 이미지. 이 묶음에는
  기준선 작업 이전부터 존재한 사용자 변경도 포함된다.
- 검사와 빌드: EditMode/PlayMode 검사, DemoPlay 전용 fixture,
  제품별 빌드 설정·도구·문서.

## Verified

- 2026-09-30 `SettingsOverlay`를 Bootstrap의 영속 `AppRoot` Canvas에 연결한 뒤
  `dotnet build remind.slnx` 경고·오류 0개와 격리된 Unity Game PlayMode 전체
  스모크를 확인했다. Home 열기·설정 저장·닫기, 열린 상태의 씬 이동 뒤
  모달 비활성화와 탐색 참조 해제를 검사했다. 실제 화면 클릭과 비율은 미확인이다.
- 일반 화면 전환의 씬 로드 요청을 Intro 시작 0.25초 뒤로 옮긴 뒤
  `dotnet build remind.slnx`와 격리된 Unity Game PlayMode 전체 스모크가
  통과했다. 실제 화면의 끊김 감소는 수동 확인이 필요하다.
- 2026-09-29 격리된 Unity 6000.3.15f1 복사본에서 Bootstrap 로딩 완료 뒤
  입력 전 자동 전환이 없고 `TryContinue()` 호출 뒤 Home 전환이 시작되는 것을
  전체 Game PlayMode 스모크로 확인했다. 실제 키·마우스·터치·게임패드 입력은
  직접 조작해 확인하지 않았다.
- 2026-09-29 격리된 Unity 6000.3.15f1 프로젝트에서 Settings Prefab 생성과
  당시 Home 인스턴스 연결, EditMode 114개, 두 곡 PlayMode 스모크, Game·ChartMaker
  Windows 빌드가 통과했다. 오버레이를 열어 값 변경·저장, 키 변경 취소,
  닫은 뒤 Home 복귀를 검사했다. 제거된 DemoPlay 런타임 씬의 기존 검사 규칙은
  `Assets/Tests/Fixtures/Scenes/DemoPlay.unity`에서 유지한다.
- Music Select에서 두 곡 각각 Play→48프레임 전환→Game→Result→Music Select를
  격리된 Unity PlayMode 스모크로 확인했다. 프레임 진행, 중복 Play 차단,
  Game 진입 뒤 오버레이 정리도 검사했다. Unity EditMode 113개와 Game Windows
  빌드가 통과했다. 실제 화면 크기·체감 속도·입력은 수동 확인 목록에 남긴다.
- `designant`와 `i` 각각 Music Select→Game 판정·점수 집계→Result 실제 표시→
  Music Select 복귀를 격리된 Unity PlayMode 스모크로 확인했다. Auto Play 결과는
  최고 점수에 저장되지 않는다. 로컬 최고 점수·즐겨찾기 저장과
  백업 복구 EditMode 테스트 2개가 통과했다. 전용 Game Windows 빌드에 Result 씬이
  포함되고 ChartMaker DLL이 빠진 것도 확인했다. ChartMaker Windows 빌드에도
  Gameplay DLL이 없다. 화면에서의 실제 키 입력과
  곡 전체 길이 재생은 별도 수동 확인이 필요하다.
- 2026-09-28 기준 격리된 Unity 6000.3.15f1 프로젝트에서 EditMode 113개가
  모두 통과했다. 기존 실패 4개를 현행 단일 `.rd` 샘플과 `rmp/` 패키지로 복구했다.
  추가된 복합 채보 검사는 Tap·Hold·Scratch·Long Scratch·BPM·스크롤·Effect를
  편집 상태에서 저장→재열기→Preview→패키지 출력→Game 구성요소 실행까지
  통과시키고 노트 지점·시간·바닥 위치·Effect 설정을 양쪽에서 대조한다.
- 설정 저장·재로드·백업 복구·값 검증 테스트와 Home Settings 오버레이→Home→
  두 곡 Game 스모크가 통과했다. 저장한 음량·판정 보정·레인 키가 Game에
  반영되는 것을 확인했다. 새 Settings 화면의 실제 표시·물리 키 변경은 수동
  확인이 남아 있다.
- 진행 기록 EditMode 검사는 실패→첫 클리어→재도전 후 플레이 횟수·클리어·
  최고 점수·최고 콤보 재로드를 확인했다. 두 곡 PlayMode 스모크는 Result의
  기록 표시, 첫 클리어 보상과 디스크 저장을 확인했다. Game·ChartMaker
  Windows 빌드도 다시 통과했다.
- 같은 격리 복사본에서 Game·ChartMaker Windows 빌드와 두 곡 PlayMode 자동
  스모크가 통과했다. 첫 곡 실패→Result→재시도→완주, 두 번째 곡 완주,
  Pause/Resume/Restart, 결과 복귀, 최고 점수·즐겨찾기 디스크 재로드를 확인했다.
  제품 빌드의 Managed DLL에는 상대 제품 assembly가 없다.
- `Play`·`Chart` Build Profile의 제품별 씬 목록·define을 구성했다. 프로필을
  직접 사용한 Windows 빌드가 통과했고 상대 제품 DLL도 포함되지 않는다. 임시
  Story·Character·ReMind·Option·Music 씬의 표시용 UI와 Home 복귀를 자동
  스모크로 확인했다. ChartMaker 빌드 뒤 Editor 활성 프로필을 원래대로 복원하여
  이어지는 Game PlayMode도 통과했다. 정식 콘텐츠 메타데이터·아트는 아직
  제공되지 않아 임시 표시다.
- Gameplay의 프레임 콜백을 정적 조사했다. 판정은 `NoteJudgementSystem`의
  단일 `LateUpdate`에서 처리하며 노트별 `Update`는 없다. 실제 프레임 시간·GC·
  메모리와 OS 호환성은 배치 스모크로 판정할 수 없어 하드웨어 계측 대상으로 남긴다.
- `dotnet build remind.slnx` 경고 0, 오류 0.
- 실제 화면, 청음, 물리 키 입력과 복합 채보의 화면 배치는 자동 검사의 범위 밖이다.

## 수동 확인 목록 — 사용자 확인 시 재개

- 두 곡과 ChartMaker UI의 화면·청음·물리 키 입력을 수동 검수한다.
  10레인 입력, 음원·판정 표시 동기화, Long/Scratch 길이·깊이·레인,
  Effect 카메라, 일시정지·재시도·결과, Music Select 미리듣기와 UI 탐색을 확인한다.
- Settings Prefab의 실제 화면 비율·겹침, 오디오 항목의 청음, 판정 보정 체감,
  레인 키 재지정·중복 거부·ESC 취소,
  게임 재실행 뒤 설정 유지와 플레이 반영을 확인한다. 사용자가 나중에 확인한다.
  자동 메서드 호출과 버튼 스모크를 물리 입력 성공으로 간주하지 않는다.
- 일반 씬의 Intro/Loop/Outro·어두운 덮개와 Music Select→Game의 흰 결정 연출이
  실제 화면 비율에서 잘리지 않고 의도한 속도로 보이는지, 전환 중 클릭·ESC와
  Game 진입 뒤 화면·음원이 자연스러운지 직접 확인한다.
- 정식 화면 아트와 곡 레벨·채보 제작자 메타데이터가 준비되면 임시 표시를
  교체하고 Game/ChartMaker 빌드에서 화면·입력을 직접 다시 확인한다.

## Next — 작업 순서 (2026-12-08 갱신)

> 현재 순서는 맨 위 [앞으로의 작업 체크리스트](#앞으로의-작업-체크리스트-2026-12-14)를 따른다. 아래는 12-08 기록이다.

ID와 완료 기준은 [ROADMAP.md의 작업 단위 W1~W10](ROADMAP.md#작업-단위-w1w10--2026-12-08)을 따른다.
결정 번호는 같은 절의 기획 결정 표다.

1. **W1 최신 커밋 기준선 재확정 — 보류(마스터 PC에 Unity 준비 대기), 미검증.**
   `d51cbef` 전체의 EditMode 실패 0, 기존 두 곡 smoke와 `ManualTestPlaySmoke` 통과,
   `Play`·`Chart` Windows 빌드 성공과 상대 제품 DLL 미포함을 확인하고 결과 보고서를
   저장소에 커밋한다. 위 표의 "부분 검증/미검증" 항목은 이 결과로 다시 판정한다.
2. **W2 작업 문서 현행화 — 이 갱신.** W1 결과가 나오면 위 표와 이 목록에 반영한다.
3. **W9 레거시·전역 상태 조사(코드 변경 없음).** `TempLoader`, `Gameplay/Demo`(실제 곡 선택·흐름 코드 포함),
   `Test.cs`, static `ChartManager`, `Find` 계열 호출의 사용처와 정리 순서를 보고한다. 정리 실행은 W3·W4 이후.
4. **W3 Game 실제 사용 검수(B1~B3), W4 ChartMaker 제작 검수(C1~C2) — W1 뒤.**
   마스터가 체크리스트대로 직접 조작하고, 결함마다 재현 절차를 남긴다. 결함은 하나씩 작은 수정으로 나눈다.
   이전 Next 1번(최종 화면·Player 실행·실입력·청음·첫 사용자 플레이)을 이어받는다.
5. **W5 출시 콘텐츠 정리(D3) — 결정 2, W1 뒤.** `super_ambulance` 빈 난이도 4개 처리,
   제작자 `Unknown` 교체, 출시 채보 전부 검증·출력·Game 재생 통과, v2 중앙 Floor/Knob 입문 채보 1개 이상.
   위 정리 제안(`.rd.bak`, 파일명 대소문자)도 이 단계 전에 결정한다.
6. **W6 정산·기억 조각 소비처 한 경로(D2c) — 결정 3·4, W1 뒤.** 이전 Next 2번을 이어받는다.
   receipt v6의 `AttemptId` 중복 방지는 완료됐다. 재전달·재시도·저장 실패에서 중복 지급과
   부분 반영 0, 새 저장 버전 이행·복구 회귀가 완료 기준이다.
7. **W7 조건부 스킬 하나(D2b) — 결정 5, W6 뒤.** 이전 Next 3번을 이어받는다. 후보는
   저체력 1회 회복이며 수치는 미정이다. W6과 같은 `GameFlowController`를 수정하므로 순서대로 진행한다.
8. **W8 Player 성능 기준선(E2a) — 결정 6, W1 뒤.** 이전 Next 5번을 이어받는다.
   2,000노트 순수 Core 66~69ms는 Player 프레임 기준이 아니다.
9. **W10 연속 도전·히든곡 한 경로 — 결정 7에서 첫 출시에 넣기로 한 경우만, W6·W7 뒤.**
   이전 Next 4번을 이어받는다.

이전 Next(2026-11-04 이전 작성)의 1~5번은 위 W3·W4, W6, W7, W10, W8로 옮겼다.
계정·업데이트·출시 수용 검수는 ROADMAP의 E3·F에서 관리한다.
남은 `TempLoader`는 W9 조사 대상이다. 위 계획 작성은 구현·배포·commit/push 실행을 뜻하지 않는다.

## Notes

Effect 작업 1~7단계는 전역 `ROADMAP.md`의 Phase 번호와 다르다.
