---
owner: human
status: todo
branch: main
updated: 2026-12-18
---

# 현재 상태 요약 (2026-12-18)

새로 들어오는 에이전트(Claude, Codex, Gemini)가 먼저 읽는 요약이다. 진행과 이력은 [공동 작업 기록](work-log.md)에서, 작업별 내용은 각 작업 파일에서 확인한다. 12-14 시점의 요약(기능 변경, 결정 대기 목록)은 이 파일의 git 이력에 있다.

## 지켜야 할 것

- 커밋과 push는 마스터가 한다. 에이전트는 작업 트리에 변경을 남기고 커밋 단위(파일 목록, 메시지)를 추천한다. 마스터가 그 자리에서 지시하면 커밋만 하고 push는 하지 않는다.
- 마스터 PC `C:\Projects\remind`의 git은 PATH에 없다. GitHub Desktop 내장 git을 쓴다. 줄바꿈은 CRLF.
- Unity 6000.3.15f1. Build Profile은 Game = `Play`, ChartMaker = `Chart`. Unity 실행은 마스터 PC에서만 가능하다. Editor가 열려 있으면 batch 실행을 못 한다. 실행하지 못한 것은 "미실행"으로 적는다.
- EditMode 전체 테스트는 마스터가 요청할 때만 돌린다(12-17 마스터 지시). 기본은 관련 테스트만 돌린다.
- EditMode 기준선은 "실패 1개 = 의도된 빈 채보" `EffectBaselineTests.Acceptance("GameScene_WiresFullSongAndFlow")`다. 고치거나 지우지 않는다.
- 관련된 코드 삭제와 리팩터링은 판단에 맡긴다(마스터 위임). 이유는 handoff 파일에 적는다.
- GitHub 원격 브랜치 삭제는 마스터가 직접 한다(에이전트 권한 없음).
- 원격 브랜치는 `main` 하나다(12-18 확인, `26f81ce`). 그 뒤의 작업은 로컬에만 있을 수 있으니 원격과 로컬이 같은지는 매번 확인한다. 병렬 작업은 worktree를 쓴다(`AGENTS.md` 5절).
- 목표나 설계를 바꾸는 결정이 남은 작업은 마스터 확인 전에 구현을 시작하지 않는다(`AGENTS.md` 6절). 조사와 초안은 가능하다.
- 보고는 한국어로 짧게. 핵심 한 줄 먼저, 경고와 숫자는 줄이지 않는다.

## 검토 대기

`review` 상태인 작업 46개다. 최근에 갱신한 순서다. 커밋이 됐어도 마스터가 `done`으로 확인하지 않은 것은 `review`로 둔다.

| 작업 | 담당 · 갱신 | 기록 |
| --- | --- | --- |
| SS+부터 A까지 랭크 기준 적용 | claude · 2026-12-18 | [rank-grades](rank-grades.md) |
| 공동 작업 기록 도입 | claude · 2026-12-18 | [work-log-setup](work-log-setup.md) |
| handoff를 relay-handoff 규칙에 맞춰 정리 | claude · 2026-12-18 | [handoff-align](handoff-align.md) |
| 재화 3종, 가격 조합, 기억 조각 규칙, 공용 해금 조건 | claude · 2026-12-17 | [currency-fragments-unlock](currency-fragments-unlock.md) |
| 추가 노트 그룹 | claude · 2026-12-17 | [extra-notes](extra-notes.md) |
| 레인 키 홀드 임시 이펙트 | claude · 2026-12-17 | [lane-hold-effect](lane-hold-effect.md) |
| 곡별 스크립트(SongScript) | claude · 2026-12-17 | [song-script](song-script.md) |
| 납치 패턴 (곡이 끝나는 순간 히든곡으로 이어 넘어가기) | claude · 2026-12-16 | [abduction-pattern](abduction-pattern.md) |
| ChartMaker 채보별 음원 기억 | claude · 2026-12-16 | [chartmaker-chart-audio-memory](chartmaker-chart-audio-memory.md) |
| 연속 도전(코스 모드) 최소 틀 | claude · 2026-12-16 | [course-mode](course-mode.md) |
| 저지연 오디오 (ASIO / FMOD) 조사·설계 | claude · 2026-12-16 | [low-latency-audio](low-latency-audio.md) |
| 곡 선택·결과 화면을 메뉴 통합 시스템에 올리기 | claude · 2026-12-16 | [menu-nav-select-result](menu-nav-select-result.md) |
| 규칙만으로 인게임을 바꿀 수 있는가 (조사) | claude · 2026-12-16 | [rule-driven-gameplay](rule-driven-gameplay.md) |
| 규칙 구조 개편 (규칙만으로 인게임 바꾸기) | claude · 2026-12-16 | [rule-structure](rule-structure.md) |
| 곡 목록 표 창 | claude · 2026-12-16 | [song-table-window](song-table-window.md) |
| 납치 전환 개선 (채보 지점, 음원 겹침, 이어받기) | claude · 2026-12-16 | [takeover-transition](takeover-transition.md) |
| rmp 재생성 실패 처리와 빌드 전 자동 재생성 | claude · 2026-12-15 | [catalog-rebuild-on-build](catalog-rebuild-on-build.md) |
| 규칙에 안 맞는 부분만 빼고 채보 저장 | claude · 2026-12-15 | [chart-save-drop-invalid](chart-save-drop-invalid.md) |
| ChartMaker 재생 때 소리가 화면보다 늦게 들림 | claude · 2026-12-15 | [chartmaker-audio-latency](chartmaker-audio-latency.md) |
| 종료 확인 창·빠른 재시작 표시를 프리팹으로, 랭크 이미지 적용 | claude · 2026-12-15 | [formal-play-ui](formal-play-ui.md) |
| 이미지 에셋 정리안 | claude · 2026-12-15 | [image-cleanup](image-cleanup.md) |
| Manual Test Play에 오디오 지연 보정 적용 | claude · 2026-12-15 | [manual-test-play-audio-delay](manual-test-play-audio-delay.md) |
| 메뉴 단축키를 한 곳으로 모으기 | claude · 2026-12-15 | [menu-shortcuts](menu-shortcuts.md) |
| PathCameraRuntimeTests가 됐다 안 됐다 하는 원인 | claude · 2026-12-15 | [path-camera-test-flaky](path-camera-test-flaky.md) |
| ReMind 메뉴 3탭 (개요·곡별 기록·수집) | claude · 2026-12-15 | [remind-records](remind-records.md) |
| 화면 전환 연출 지우기 | claude · 2026-12-15 | [remove-scene-transition](remove-scene-transition.md) |
| 곡 데이터를 ScriptableObject로 전환 | claude · 2026-12-15 | [song-data-asset](song-data-asset.md) |
| 곡 진입 연출 창 | claude · 2026-12-15 | [song-intro](song-intro.md) |
| 곡 상점 틀 | claude · 2026-12-15 | [song-shop](song-shop.md) |
| 폭풍 게이지 (HealthGaugeType.Storm) | claude · 2026-12-15 | [storm-gauge](storm-gauge.md) |
| 스토리 읽기 골격 | claude · 2026-12-15 | [story-reading](story-reading.md) |
| 곡·난이도별 최고 램프 저장 | codex · 2026-12-14 | [clear-lamp](clear-lamp.md) |
| 현행 문서 대조 | codex · 2026-12-14 | [docs-code-sync](docs-code-sync.md) |
| Floor 단타 프리팹 연결 맞추기 | claude · 2026-12-14 | [floor-tap-prefab-link](floor-tap-prefab-link.md) |
| Game 정보 구조와 화면 흐름 | codex · 2026-12-14 | [game-ia](game-ia.md) |
| Game 화면 흐름 설계 | codex · 2026-12-14 | [game-screen-flow](game-screen-flow.md) |
| 롱노트 구간/틱 판정 | claude · 2026-12-14 | [long-note-ticks](long-note-ticks.md) |
| Normal 게이지 노트 수 보정 | claude · 2026-12-14 | [normal-gauge-scale](normal-gauge-scale.md) |
| 한 판의 구현 현황과 결정 목록 | codex · 2026-12-14 | [play-session](play-session.md) |
| 기능별 커밋과 원격 반영 | codex · 2026-12-14 | [publish-gameplay](publish-gameplay.md) |
| 설정창 확장 (화면 탭, 예약 키, 옵션 패널, 자동 보정, 오디오 버퍼) | claude · 2026-12-14 | [settings-expansion](settings-expansion.md) |
| 세션 시작 시 스캔 범위 규칙 | claude · 2026-12-14 | [startup-scan-rule](startup-scan-rule.md) |
| 폭풍 게이지 바 (게임 화면) | claude · 2026-12-14 | [storm-gauge-bar](storm-gauge-bar.md) |
| 스토리 해금 조건 추상화 | claude · 2026-12-14 | [story-unlock-conditions](story-unlock-conditions.md) |
| 화면 작은 정리 묶음 (F10, 즐겨찾기, 시작 키, 라벨, 중복 버튼) | claude · 2026-12-14 | [ui-small-cleanup](ui-small-cleanup.md) |
| 세계관 설정집 정리 | codex · 2026-12-14 | [world-setting](world-setting.md) |

## 검증 상태

- EditMode 전체: 마지막 실행은 12-17(Editor, Unity MCP), 732개 중 730 통과. 실패 2개는 의도된 빈 채보 1개와 `PlayRuleTests.DebugGaugeChangeSurvivesTheNextJudgement`다. 뒤의 것은 테스트만 고쳐 단독 재실행은 통과했고 전체 재실행은 하지 않았다([rule-structure](rule-structure.md)).
- 그 뒤의 변경(추가 노트 그룹, 재화·해금, SSS·SSS+ 랭크, 레인 홀드 이펙트)은 관련 테스트만 돌렸다. 숫자는 각 작업 파일에 있다.
- 12-18 레인 홀드 이펙트 변경(정렬 순서, 세운 기둥, 판정 색)은 `LaneHoldEffectTests` 3개만 통과했다(328d49b). 실화면은 미검증이다([lane-hold-effect](lane-hold-effect.md)).
- 빌드: 12-15에 마스터가 Game 빌드를 확인했다([image-cleanup](image-cleanup.md)). 그 뒤 소스 기준 빌드 기록은 없다.
- 실플레이: 작업마다 다르다. 각 작업 파일의 "미검증"과 Next를 본다.
