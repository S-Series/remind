# handoff/

여러 AI 에이전트(Claude, Codex, Gemini)와 마스터가 작업을 넘겨주고 이어받는 곳이다. 규칙의 원문은 `AGENTS.md` 13절이다.

## 쓰는 법

1. 작업 하나에 파일 하나: `handoff/<slug>.md`. slug는 영문 소문자와 `-` (예: `system-gauge-w7.md`).
2. 새 작업은 `_TEMPLATE.md`를 복사해서 만든다.
3. 작업을 잡을 때 `owner`를 자기 이름으로, `status`를 `in-progress`로 바꾸고 `updated`를 갱신한다.
4. 손을 뗄 때(세션 종료, 막힘, 검토 요청)는 반드시 Done / Next / Blockers를 채운다. 다음 사람이 이 파일만 읽고 이어갈 수 있어야 한다.
5. 하나의 공유 보드 파일은 만들지 않는다. 여러 에이전트가 같은 파일을 고치면 병합 충돌이 난다.

## 상태 흐름

```text
todo -> in-progress -> review -> done
             |    ^
             v    |
           blocked
```

| status | 뜻 |
| --- | --- |
| `todo` | 아무도 잡지 않음 |
| `in-progress` | `owner`가 작업 중. 다른 에이전트는 이 작업의 파일과 브랜치를 건드리지 않는다 |
| `blocked` | 마스터 결정, Unity 검증 등 외부 조건을 기다림. Blockers에 무엇을 기다리는지 적는다 |
| `review` | 구현 끝, 마스터 검토·커밋 대기 |
| `done` | 마스터가 확인하고 커밋함. 파일은 기록으로 남기거나 마스터가 지운다 |

## owner 값

`claude` | `codex` | `gemini` | `human`
