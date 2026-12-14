---
owner: claude
status: done
branch: main
updated: 2026-12-14
---

# 멀티 에이전트 인수인계 구조 도입

Claude, Codex, Gemini가 같은 규칙(`AGENTS.md`)을 읽고 작업별 파일로 넘겨받게 한다.

## Done

- `AGENTS.md`에 13절(멀티 에이전트 협업)을 덧붙임. 1~12절은 그대로.
- `CLAUDE.md`(`@AGENTS.md`), `GEMINI.md`, `.gemini/settings.json`(`context.fileName`) 추가.
- `docs/SPEC.md`: 어셈블리, 씬, 검증 명령, 문서 지도.
- `handoff/README.md`, `_TEMPLATE.md`, 이 파일.
- `.gitignore`에 `/.worktrees/` 추가.

## Next

- 협업 규칙과 인수인계 문서는 main에 반영됐다.
- 진행 중인 작업(W1~W10)을 handoff 파일로 옮길지 결정.

## Blockers

- 없음. Unity와 무관한 문서 변경이라 컴파일·테스트 영향 없음.
