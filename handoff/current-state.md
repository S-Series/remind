---
owner: human
status: todo
branch: main
updated: 2026-12-10
---

# 현재 상태 요약 (2026-12-10)

새로 들어오는 에이전트(Claude, Codex, Gemini)가 먼저 읽는 요약이다. 작업 보드가 아니다.
작업을 잡을 때는 `handoff/<slug>.md`를 따로 만든다. 자세한 기록은 `Assets/Docs/TASKS.md` 맨 위 절에 있다.

## 지켜야 할 것

- 커밋과 push는 마스터가 한다. 에이전트는 작업 트리에 변경을 남기고 커밋 단위(파일 목록, 메시지)를 추천한다. 마스터가 그 자리에서 지시하면 커밋만 하고 push는 하지 않는다.
- 마스터 PC `C:\Projects\remind`의 git은 PATH에 없다. GitHub Desktop 내장 git을 쓴다. 줄바꿈은 CRLF.
- Unity 6000.3.15f1. Build Profile은 Game = `Play`, ChartMaker = `Chart`. Unity 실행은 마스터 PC에서만 가능하다. 실행하지 못한 것은 "미실행"으로 적는다.
- EditMode 기준선: 2026-12-09 15:20 실행에서 605개 중 604 통과. 실패 1개는 의도된 빈 채보 `EffectBaselineTests.Acceptance("GameScene_WiresFullSongAndFlow")`다. 고치거나 지우지 않는다. 그 뒤 롱노트(+9)·폭풍 오버레이(+1) 테스트가 들어갔고 전체 실행 기록은 없다.
- 관련된 코드 삭제와 리팩터링은 판단에 맡긴다(마스터 위임). 이유는 handoff 파일에 적는다.
- GitHub 원격 브랜치 삭제는 마스터가 직접 한다(에이전트 권한 없음).
- 브랜치는 로컬·원격 모두 `main`만 있다. 병렬 작업은 `AGENTS.md` 13.5절의 worktree를 쓴다.
- 보고는 한국어로 짧게. 핵심 한 줄 먼저, 경고와 숫자는 줄이지 않는다.

## Done (12-08 ~ 12-10, 모두 main)

- 폭풍 게이지(`HealthGaugeType.Storm`) + 디버그 오버레이(`F3`). 12-10 값: 초당 0.15, P+ +0.25, P +0.2, Great +0.1, Miss -0.9, 체력 35 이하 Miss -0.5, 관성 800ms / k 0.5 / ×3
- `GameSettings` + 공용 `SettingsPopup`, 노트 속도·화면 보정·Early/Late 표시. 구 설정창 삭제
- Normal 게이지 노트 수 보정(기준 200)
- 롱노트 판정선 처리와 다시 잡기
- W9 런타임 `Find` 27 → 0, 구형 리더 v6~v8 삭제, `EditModeIsolatedFixture`
- 12-10 마스터 실플레이: 폭풍 게이지·설정창·롱노트 정상

## Next (우선순위 순)

1. push (마스터)
2. 폭풍 수치 재튜닝 — 마스터 결정
3. ChartMaker 수동 검수 (마스터): Chart Data 팝업, 저장·열기, 노트 끌기
4. EditMode 전체·두 빌드 재실행 (마스터 PC)
5. 클리어 램프·랭크 — 마스터 결정 (P+ 가중치가 P와 같음, 최고 랭크 S 95%)
6. 시스템 게이지 골격 — 마스터 결정 (`data.json`의 `systemGaugeId` 위치 미확정)
7. 폭풍 캐릭터·전용 에셋·게이지 바
8. 상점·가격·재화 정책 — 마스터 결정 (`TryPurchaseSong`은 있음)
9. `.rd.bak` 처리 — 마스터 결정
10. `Test.cs`·DemoPlay fixture 유지 여부 — 마스터 결정
11. 연속 도전·히든곡(W10 보류), Story 메뉴(나중)

전체 목록과 설명: `Assets/Docs/TASKS.md`의 "앞으로의 작업 체크리스트".

## Blockers

- 폭풍 10% 값은 사실상 실패가 나지 않는다(시간 감소 총 18, Miss 약 110회). 재튜닝 전에는 폭풍 난이도를 전제로 한 작업을 하지 않는다.
- "마스터 결정" 항목은 결정 전에 구현을 시작하지 않는다. 조사와 초안은 가능하다.
- 이 파일은 날짜가 지나면 낡는다. `updated`가 오래됐으면 TASKS.md를 기준으로 본다.
