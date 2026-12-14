---
owner: codex
status: review
branch: main
updated: 2026-12-14
---

# Game 정보 구조와 화면 흐름

메뉴·한 판·결과의 Mermaid 흐름을 정리하고 현재 구현과 제안을 구분한다.

## Done

- [Game IA](../Assets/Docs/GameIA.md)에 전체 메뉴, 한 판의 전환, 결과와 저장을 Mermaid 3개로 정리했다. main 93193ba와 로컬 설정창 확장을 구분했다.
- ScreenFlow의 이전 흐름도는 새 문서 링크로 교체해 두 곳의 내용이 달라지는 문제를 피했다. ScreenFlow와 PlaySession의 단축키·결과 버튼도 맞췄다.
- Mermaid 11에서 3개 모두 파싱했다. 문서 상대 링크와 변경분 공백을 확인했다.

## Next

- World 도전 후 복귀 위치와 Profile 표시 범위가 결정되면 메뉴 흐름을 갱신한다.

## Blockers

- 문서 작업으로 Unity 미실행. 실제 화면과 Mermaid 렌더링 배치는 미검증이다. 설정창 확장은 별도 로컬 작업이다.
