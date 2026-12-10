# ReMind 기술 참고 (SPEC)

`AGENTS.md`에 넣기엔 긴 참고 자료를 모은다. 설계와 현재 상태의 원문은 `Assets/Docs`에 있고, 이 문서는 그 위치와 실행 방법만 가리킨다. 같은 내용을 여기에 복사하지 않는다.

## 1. 환경

| 항목 | 값 |
| --- | --- |
| Unity | `ProjectSettings/ProjectVersion.txt` 기준 (작성 시점 6000.3.15f1) |
| Build Profile | `Assets/Settings/Build Profiles/Play.asset` (Game), `Chart.asset` (ChartMaker) |
| Unity 실행 가능 위치 | 마스터 PC `C:\Projects\remind`만. 클라우드 에이전트 컨테이너에는 Unity가 없다 |
| git | 마스터 PC에서는 PATH에 없음. GitHub Desktop이 가진 git을 사용 |
| 줄바꿈 | `.gitattributes`의 `* text=auto`. 마스터 PC 작업 폴더는 CRLF |

## 2. 어셈블리

| 영역 | asmdef | 위치 |
| --- | --- | --- |
| Shared 채보 코어 | `REmind.ChartCore` | `Assets/Scripts/ChartCoreDomain` |
| Shared 노트 규칙 | `REmind.NoteRules` | `Assets/Scripts/SharedNoteRules` |
| Shared 공용 | `REmind.Common` | `Assets/Scripts/Common` |
| Shared 표현 | `REmind.Presentation` | `Assets/Scripts/SharedPresentation` |
| Game | `REmind.Gameplay` | `Assets/Scripts/Gameplay` |
| ChartMaker | `REmind.ChartMaker` | `Assets/Scripts/ChartMaker` |
| 재킷 모션 | `REmind.JacketMotion` (+ `.Editor`, `.Demo`) | `Assets/Presentation/JacketMotion` |

테스트 어셈블리(EditMode): `REmind.ChartCore.Tests`, `REmind.Gameplay.Tests`, `REmind.ChartMaker.Tests`, `REmind.EffectIntegration.Tests` (`Assets/Tests/EditMode`), `REmind.JacketMotion.Tests` (`Assets/Presentation/JacketMotion/Tests`).

## 3. 씬

`Assets/Scenes`: `Bootstrap`, `Home`, `MusicSelect`, `Game`, `Result`, `ChartMaker`, `TestPlay`, `ReMind`. `prev/`는 이전 판 보관용이다.

## 4. 검증 명령 (마스터 PC, PowerShell)

Unity Editor가 열려 있으면 batch 실행은 거절된다. 결과는 매번 새 `Logs/...` 폴더에 남는다(`Logs`는 git 제외).

```powershell
# EditMode 전체
.\Tools\Run-EffectBaseline.ps1
# ChartCore 테스트만
.\Tools\Run-EffectBaseline.ps1 -CoreOnly
```

EditMode 기준선(2026-12-09 15:20 실행): 605개 중 604 통과. 실패 1개는 의도된 빈 채보
`EffectBaselineTests.Acceptance("GameScene_WiresFullSongAndFlow")`이며 고칠 대상이 아니다.
실패가 2개 이상이면 회귀로 본다. 최신 수치는 `Assets/Docs/TASKS.md` 맨 위 현황에 적는다.

수동 Test Play 스모크(격리 체크아웃에서): `Assets/Docs/MIGRATION.md`의 `ManualTestPlaySmoke.Run` 명령.
판정 성능 기준선: `Tools/Performance/README.md`.
Unity MCP 연결: `Tools/UnityMcp/README.md`.

## 5. 설계 문서 지도

| 알고 싶은 것 | 문서 |
| --- | --- |
| 무엇을 만드는가 | `Assets/Docs/PRODUCT.md`, `GameOverview.md` |
| 목표 구조 | `Assets/Docs/ARCHITECTURE.md`, `GameplayStructure.md` |
| 구조 개편 상태 | `Assets/Docs/MIGRATION.md`, `ChartCoreRefactoring.md` |
| 순서와 현재 작업 | `Assets/Docs/ROADMAP.md`, `TASKS.md`, `Milestones.md`. 에이전트용 요약은 `handoff/current-state.md` |
| 채보 포맷 | `Assets/Docs/ChartFormat.md` |
| 판정과 리듬 규칙 | `Assets/Docs/RhythmSystem.md` |
| 곡·해금·인벤토리 | `Assets/Docs/MusicContent.md`, `Inventory.md` |
| Effect·기믹 | `Assets/Docs/EffectGimmickGuide.md`, `EffectGimmickHandoff.md` |
