---
owner: human
status: todo
branch: main
updated: 2026-12-14
---

# 현재 상태 요약 (2026-12-14)

새로 들어오는 에이전트(Claude, Codex, Gemini)가 먼저 읽는 요약이다. 담당자별 진행과 완료 이력은 [공동 작업 기록](work-log.md)에서 확인한다.
작업을 잡을 때는 `handoff/<slug>.md`를 따로 만들고 상태가 바뀔 때마다 공동 기록에 추가한다. 자세한 기록은 `Assets/Docs/TASKS.md` 맨 위 절에 있다.

[한 판의 구현 현황](../Assets/Docs/PlaySession.md)과 [기능별 커밋 내역](publish-gameplay.md)을 확인한다. 진행 저장 v7과 랭크 확장까지 반영했다. 선별 EditMode 106/106 통과. 기존 폰트 변경은 제외했고 실플레이와 최신 빌드는 미검증이다.

## 지켜야 할 것

- 커밋과 push는 마스터가 한다. 에이전트는 작업 트리에 변경을 남기고 커밋 단위(파일 목록, 메시지)를 추천한다. 마스터가 그 자리에서 지시하면 커밋만 하고 push는 하지 않는다.
- 마스터 PC `C:\Projects\remind`의 git은 PATH에 없다. GitHub Desktop 내장 git을 쓴다. 줄바꿈은 CRLF.
- Unity 6000.3.15f1. Build Profile은 Game = `Play`, ChartMaker = `Chart`. Unity 실행은 마스터 PC에서만 가능하다. 실행하지 못한 것은 "미실행"으로 적는다.
- EditMode 기준선은 "실패 1개 = 의도된 빈 채보" `EffectBaselineTests.Acceptance("GameScene_WiresFullSongAndFlow")`다. 고치거나 지우지 않는다.
- 관련된 코드 삭제와 리팩터링은 판단에 맡긴다(마스터 위임). 이유는 handoff 파일에 적는다.
- GitHub 원격 브랜치 삭제는 마스터가 직접 한다(에이전트 권한 없음).
- 브랜치는 로컬·원격 모두 `main`만 있다. 이번 작업의 로컬·원격 시작점은 `55331a1`이다. 병렬 작업은 `AGENTS.md` 13.5절의 worktree를 쓴다.
- "마스터 결정" 항목은 결정 전에 구현을 시작하지 않는다. 조사와 초안은 가능하다.
- 보고는 한국어로 짧게. 핵심 한 줄 먼저, 경고와 숫자는 줄이지 않는다.

## 12-14 기능 변경 (로컬 커밋됨, 모두 `review`)

문서 대조 결과는 [현행 문서 정리](docs-code-sync.md)에 기록했다.
세계관 설정집은 `Assets/Docs/WorldSetting.md`에 새로 정리했다([기록](world-setting.md)). 둘 다 문서만 바꾼 변경이고 `3a5f802`에 커밋됐다(owner `codex`, `review`).

| 작업 | 내용 | 기록 |
| --- | --- | --- |
| 폭풍 수치 50% + 전용 에셋 | 초당 0.75, P+ +1.25, P +1, Great +0.5, Miss -4.5, 체력 35 이하 Miss -2.5. 관성 800ms / k 0.5 / ×3 유지. `StormGameRuleConfig.asset`(시작 100) 추가, `DefaultGameRuleConfig.asset`은 Normal로 복구 | `handoff/storm-gauge.md` |
| `non` 임시 Storm 연결 (12-15 해제) | 12-15 마스터 결정으로 `non.asset`의 gaugeRule을 Default(Normal)로 되돌렸다. Storm 에셋은 폭풍 캐릭터용으로 남김 | `handoff/storm-gauge.md` |
| 폭풍 게이지 바 | `StormGaugeBar` + `Game.unity`의 `Ceil Canvas/Storm Gauge Bar`. 임시 단색 막대, Storm일 때만 보임 | `handoff/storm-gauge-bar.md` |
| 롱노트 틱 판정 | 틱 간격 16분음표, 틱 비중 탭의 1/4, 다시 잡은 토막 하나만 Miss. 공용 규칙 `LongNoteTickRule`(ChartCore) | `handoff/long-note-ticks.md` |
| 스토리 해금 조건 | `IStoryUnlockCondition` + 조합 조건(`AllOf`/`AnyOf`), 새 파일만 추가. 아직 어떤 화면도 호출하지 않는다 | `handoff/story-unlock-conditions.md` |

## 검증 상태

- EditMode: 2026-12-14 12:07, 마스터 PC, 위 변경이 모두 들어간 커밋 전 작업 폴더에서 **635개 중 634 통과**. 실패 1개는 의도된 빈 채보다.
- 빌드: `Play`·`Chart` 둘 다 12-14 09:35~09:37에 성공. **이 빌드는 롱노트 틱·게이지 바·스토리 조건이 들어가기 전이다.** 지금 소스 기준 빌드는 미실행.
- `Game.unity`의 `Storm Gauge Bar`가 `Core System`의 `GameplaySessionState`를 참조함을 YAML에서 확인했다. Unity 씬 로드와 실제 배치·겹침, 폭풍 수치와 롱노트 틱 체감은 미검증이다.

## 12-14 이전 작업 기록 (55331a1까지)

아래 커밋은 이번 작업 시작 시 원격 main에 포함돼 있었다.

- `ff3a4b3` `feat: add story unlock conditions`
- `e245596` `feat: add long note ticks, storm gauge bar and 50 percent storm values`. 폭풍과 롱노트가 `StormGauge.cs`, `StormGaugeTests.cs`에 섞여 있어 한 커밋으로 묶었다. EditMode도 합친 상태로만 확인했다.
- `3a5f802` `docs: sync docs with code and add world setting`
- 미커밋으로 남긴 것: `Assets/Art/Fonts/NanumMyeongjo SDF.asset`(1088줄). 어느 작업에도 속하지 않는다. Unity가 글꼴 아틀라스를 다시 쓴 것으로 보이지만 확인하지 않았다. 처리는 마스터가 정한다.
- 12-14 원격 조회 결과 브랜치는 `main` 하나다.

## 결정된 것 (12-14)

- 폭풍 수치는 원래 값의 50%.
- 롱노트 틱은 16분음표, 비중은 탭의 1/4.
- 화면 흐름과 스토리 방향: `handoff/ui-flow-decisions.md`에 전부 있다. 핵심은 스토리만 Arcaea식(월드 맵 없음), "히든"은 둘 다(조건 + 표시 방식), 설정 키는 F10 하나.

## Next (우선순위 순)

1. 12-14 변경 실플레이 확인 (마스터)
2. 작업 폴더 기준 두 빌드 재실행 (마스터 PC)
3. 화면 정리 작은 것들: 즐겨찾기 키, 정렬·필터 라벨, Home·결과의 중복 버튼, 설정 키 F10 통일 (`handoff/ui-flow-decisions.md`)
4. 스토리 읽기 골격: 항목 데이터, 읽은 항목 저장, 목록·읽기 화면, 결과 화면 알림 (`handoff/story-unlock-conditions.md`의 Next)
5. 곡별 옵션 패널과 빠른 재시작
6. ChartMaker 수동 검수 (마스터): Chart Data 팝업, 저장·열기, 노트 끌기
7. 기록·수집 화면(ReMind 메뉴)과 판정 상세

전체 목록과 설명: `Assets/Docs/TASKS.md`의 "앞으로의 작업 체크리스트".

[클리어 램프와 판정 비중](clear-lamp.md), [SS+부터 A까지 랭크](rank-grades.md)는 적용했다. 신규 랭크 이미지는 보류한다.

## 마스터 결정 대기

- 폭풍 캐릭터: 이름, 초상화, 소유 방식. `non`은 12-15에 Normal(Default 에셋)로 되돌렸다. 폭풍 캐릭터가 생기기 전까지 Game에서 폭풍 게이지를 고를 방법이 없다.
- 상점: 12-15에 정함(기억 조각만, 곡만, 곡당 기본 5조각). 틀은 [song-shop](song-shop.md). 남은 결정은 어느 곡을 구매곡으로 할지, Home의 상점 버튼 위치.
- 화면 세부 3개: 빠른 재시작에 쓸 키와 누르는 시간, 옵션 패널을 여는 키, 기록·수집 화면에 넣을 항목의 범위.
- 시스템 게이지 골격 (`data.json`의 `systemGaugeId` 위치 미확정).
- 폭풍 임의값: 기준 길이 120초, 관성 반감기 800ms / k 0.5 / 상한 ×3.
- 롱노트: 누르는 중 이펙트, 고BPM에서 틱 간격, End release 판정 유지 여부.
- `.rd.bak` 처리, `Test.cs`·DemoPlay fixture 유지 여부, Normal 게이지 기준 노트 200.
- 연속 도전·히든곡은 첫 출시 이후로 미룸(W10 보류).

## Blockers

- 이 파일은 날짜가 지나면 낡는다. `updated`가 오래됐으면 TASKS.md를 기준으로 본다.
