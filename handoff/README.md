# handoff/

여러 AI 에이전트(Claude, Codex, Gemini)와 마스터가 작업을 넘겨주고 이어받는 곳이다. 규칙의 원문은 `AGENTS.md` 13절이다.

## 쓰는 법

1. 작업 하나에 파일 하나: `handoff/<slug>.md`. slug는 영문 소문자와 `-` (예: `system-gauge-w7.md`).
2. 새 작업은 `_TEMPLATE.md`를 복사해서 만든다.
3. 작업을 잡을 때 `owner`를 자기 이름으로, `status`를 `in-progress`로 바꾸고 `updated`를 갱신한다.
4. 손을 뗄 때(세션 종료, 막힘, 검토 요청)는 반드시 Done / Next / Blockers를 채운다. 다음 사람이 이 파일만 읽고 이어갈 수 있어야 한다.
5. 시작할 때와 담당자·상태가 바뀔 때 [공동 작업 기록](work-log.md) 표 끝에 한 줄을 추가한다. 상세 내용은 작업별 파일에만 쓴다. 같은 작업은 같은 링크를 쓴다.
6. 담당은 owner와 대화 역할을 함께 적는다. 예를 들어 `codex · 게임 시스템`과 `codex · 이미지 생성`을 구분한다. 실제 검증 여부와 남은 확인을 짧게 쓴다.
7. 한 폴더를 동시에 편집하지 않는다. 병렬 작업은 각 worktree에 추가하고 병합 시 두 기록 모두 남긴다. 작업별 파일이 기준이며 정정도 새 행으로 남긴다.

추가할 행의 형식은 다음과 같다.

```md
| YYYY-MM-DD | owner · 역할 | [작업명](slug.md) | review | 구현 범위, 검증 결과와 미확인 사항 |
```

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
