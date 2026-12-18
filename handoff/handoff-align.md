---
owner: claude
status: review
branch: main
updated: 2026-12-18
---

# handoff를 relay-handoff 규칙에 맞춰 정리

handoff/의 파일들이 relay-handoff 규칙(작업당 파일 하나, 앞머리 4개 키, Done / Next / Blockers, 기록과 작업 파일의 일치)을 따르는지 확인하고 어긋난 곳만 고친다(2026-12-18 마스터 지시).

## Done

- [현재 상태](current-state.md)를 12-18 기준으로 다시 썼다(지켜야 할 것, 검토 대기 표, 검증 상태). 12-14 요약은 git 이력에 있다.
- README의 규칙 원문 위치를 `AGENTS.md` 5절로 고치고 읽는 순서를 적었다.
- Done / Next / Blockers 절이 빠진 파일 7개에 절을 맞췄다: abduction-pattern, takeover-transition, rule-driven-gameplay, rule-structure, low-latency-audio, chartmaker-audio-latency, image-cleanup. 내용은 바꾸지 않고 제목을 바꾸거나 빠진 절을 덧붙였다.
- 기록과 담당이 달랐던 rank-grades, work-log-setup의 owner를 마지막 작업자 claude로 맞췄다. remove-v8-effect-reader 앞머리의 주석을 지웠다.
- 기록에 행이 없던 song-intro의 행을 추가했다.
- 기록 행 106개(정리 전)의 형식(칸 5개, 링크)은 모두 맞고, 링크가 가리키는 파일도 모두 있다. 파일 이름에 날짜가 든 것은 없다.
- AGENTS.md 5절을 relay 스킬(`/relay:handoff`, `/relay:commit`, `/relay:handoff-compress`)을 가리키게 고치고 프로젝트 고유 규칙만 남겼다. 커밋 규칙, Unity가 다시 쓰는 파일 제외, 관련 테스트만 실행 규칙을 추가했다(061e712).

## Next

- 마스터: `review`로 남은 작업 중 확인과 커밋이 끝난 것을 `done`으로 바꿀지 정한다. 에이전트는 추정으로 바꾸지 않았다.
- work-log.md의 기록이 110행(약 45KB)이고 image-cleanup.md가 150줄을 넘는다. 줄이려면 relay-handoff-compress를 쓴다.

## Blockers

- 없음. Unity 실행이 필요 없는 문서 작업이다. `agent/claude-song-intro` 브랜치와 worktree가 아직 있는지는 확인하지 않았다.
