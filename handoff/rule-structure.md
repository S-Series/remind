---
owner: claude
status: review
branch: main
updated: 2026-12-16
---

# 규칙 구조 개편 (규칙만으로 인게임 바꾸기)

담당: claude · 곡 목록 표. 미커밋. 조사 기록은 [rule-driven-gameplay.md](rule-driven-gameplay.md).

마스터 지시(2026-12-16): "우선 구조부터 개편하자". 기믹 자체는 만들지 않고 확장점만 만들었다. 수치를 임의로 정하지 않으려고 검증용 규칙은 테스트 안에만 있다(`PlayRuleTests`). 게임에 등록된 규칙 에셋은 없으므로 지금 플레이는 전과 같아야 한다.

## 한눈에

규칙 하나 = 에셋 하나(`PlayRuleDefinition`, 추상). `GameRuleConfig`(게이지 규칙 에셋)의 `Play Rules` 목록에 넣으면 그 config로 시작하는 판에 적용된다. 캐릭터 게이지, 납치의 `targetGaugeRule`, 해금 도전 Rule 모두 `GameRuleConfig`이므로 같은 경로를 탄다.

규칙 하나가 내놓을 수 있는 것(필요한 것만 구현):

| 무엇 | 재정의할 것 | 언제 실행 |
| --- | --- | --- |
| 판정·체력·점수·콤보·실패·클리어 | `CreateSession()` -> `PlayRuleSession` | 판정 때 |
| 쌓이는 규칙(연속 미스 등) | `PlayRuleSession.OnJudgementCommitted` | 판정 확정마다 1번 |
| 채보 변형(속도, 노트 이동) | `ChartTransform` -> `IChartTransform` | 곡 준비 때 1번 |
| 연출·HUD | `presentationPrefab` 칸 + `IPlayRulePresenter` | 판 시작 때 생성 |
| 전용 게이지 | `CreateGauge()` -> `PlayGauge` | 판 시작 때 생성 |
| 액티브 입력 | `PlayGauge.HandleAction`, `PlayRuleSession.OnRuleAction` | 플레이어가 누를 때 |

## 1. 규칙 묶음, 우선순위, 판정 확정 통지

- `Assets/Scripts/Gameplay/Core/Rules/Modifiers/PlayRuleDefinition.cs`: `PlayRuleDefinition`(에셋, 값만), `PlayRuleSession`(한 판의 상태), `IRuleJudgementListener`, `RuleJudgementCommit`.
- 에셋에는 상태를 두지 않는다. 판을 시작할 때마다(재시작, 납치 포함) 세션을 새로 만들어서 이전 판의 상태가 넘어오지 않는다.
- `GameRule.BeginSessionConfigChange`가 세션을 만들고 Commit 때 붙이고 Rollback·Clear 때 뗀다. 게이지 규칙 확정과 같은 경계다.
- 우선순위: `RegisterModifier(modifier, priority)`. 낮은 값이 먼저, 같으면 등록 순서. 채보 이펙트의 피해 배율은 0이다. 규칙 에셋의 `priority` 칸으로 정한다.
- 판정 확정 통지: `GameplaySessionState`가 체력·점수·콤보를 적용한 뒤, 실패·클리어를 묻기 전에 `GameRule.NotifyJudgementCommitted`를 1번 부른다. 그래서 "이번 미스로 3연속" 같은 규칙이 그 판정에서 바로 실패를 낼 수 있다.
- 주의: `Modify...` 함수 안에서 상태를 바꾸면 안 된다(여러 번 불린다). 세는 일은 `OnJudgementCommitted`에서만.
- 체력 증감은 `ModifyHealthDelta(double ...)` 하나만 재정의하면 정수 게이지와 소수 게이지 양쪽에 적용된다.

## 2. 준비 단계 채보 변형

- Shared: `Assets/Scripts/ChartCoreDomain/IChartTransform.cs`. `RuntimeChartPackageCodec.Import(json, transforms)`가 저장된 채보를 문서로 되살린 뒤, 컴파일 전에 변형을 순서대로 적용한다. 결과는 컴파일러가 평소처럼 검증한다(잘못된 변형은 `FormatException`).
- Game: `GameplayChartPreparation.PrepareTransformed`, `GameRuleConfig.GetChartTransforms()`(우선순위 순), `GameplayChartSessionController.PreparedRule`.
- 채보를 준비한 규칙과 시작하려는 규칙이 다르고 둘 중 하나라도 채보를 바꾸면 시작을 거부한다(보이는 채보와 판정 채보가 달라지는 것을 막는다).
- 판정 시각은 변형으로 바뀌지 않는다(속도 변화의 경우). 노트를 옮기는 변형은 당연히 판정 대상도 같이 바뀐다.
- 이펙트 이벤트를 추가·삭제하는 변형은 안 된다(파라미터 개수 검증에 걸린다).
- ChartMaker 미리보기에는 연결하지 않았다. 인터페이스가 Shared에 있어서 같은 변형을 쓸 수 있다.
- `Prepare`는 테스트가 이름으로 찾기 때문에 오버로드를 만들지 않고 `PrepareTransformed`로 따로 뒀다.

## 3. 표시 훅

- 규칙 에셋의 `presentationPrefab`. 판이 시작될 때(`GameFlowController.ShowRulePresentation`) "Play Rule Presentation" 아래에 만들고, 다음 시작 때 지우고 다시 만든다.
- 프리팹 안의 `IPlayRulePresenter` 컴포넌트는 `PlayRuleView`를 받는다: 세션 상태(체력, 최대치, 콤보, 점수, `StateChanged`), `GameRule`, 판정 이벤트, 채보 시각, 판정선 위치, 노트가 오는 방향. 읽기 전용이고 유일한 예외가 액션 전달(5번)이다.
- 연출만 있는 규칙은 `VisualPlayRule`(메뉴 REmind/Gameplay/Play Rule (Visual Only)).
- 노트 사라짐: `Assets/Art/Rendering/NoteVisibility.hlsl`의 전역 값 3개를 `NoteLineFade.Set`(Shared)이 한 번 넣는다. 노트마다 도는 코드는 없다. 샘플 컴포넌트 `NoteLineFadePresenter`(거리 두 칸, 기본 0 = 꺼짐).
- **셰이더 2개를 고쳤다:** `BoxNote.shader`, `LongCMRibbon.shader`(알파에 가시성 값을 곱함). 값을 안 넣으면 1이라 평소와 같다.
- 한계: `_Glow.mat`(다른 셰이더)과 Knob 리본은 사라짐 대상이 아니다. 판정선 위치는 "노트 필드 원점이 시작 시점의 판정선"이라는 가정으로 계산한다(`DemoPlayController.JudgementLinePosition`). 화면 오프셋 설정은 반영하지 않았다.
- 납치의 `anomalyPrefab`은 그대로 뒀다(곡 단위 연출). 규칙 단위 연출은 이 훅을 쓴다.

## 4. 게이지 끼워 넣기

- `Assets/Scripts/Gameplay/Core/Rules/PlayGauge.cs`: `PlayGauge`(추상), `GaugeStart`, `LifeGauge`(Normal·Easy·Hard·Special Hard), `StormPlayGauge`(Storm).
- `GameplaySessionState`의 Storm 분기를 없앴다. 이제 `gauge.Advance(시각)`과 `gauge.ApplyJudgement(...)`만 부른다. 계산식은 옮기지 않았다. 내장 게이지 둘은 기존 `GameRule.ApplyHealthDelta`, `ApplyStormJudgement`를 그대로 부른다.
- 규칙이 `CreateGauge`로 자기 게이지를 내면 내장 게이지 대신 쓴다. 한 config에 게이지를 내는 규칙이 둘이면 시작 때 오류다.
- 전용 게이지는 판정 증감에 `GameRule.ModifyHealthDelta`를 거쳐야 다른 규칙과 채보 이펙트의 피해 배율이 같이 적용된다.
- `GameplaySessionState.CurrentMaxHealth`, `Gauge` 추가. 최대치가 줄어드는 게이지는 여기서 읽는다. **기존 HUD는 아직 `BaseMaxHealth`(고정값)를 쓴다.** 최대치가 변하는 게이지를 실제로 넣을 때 HUD와 납치 조건(`SongTakeoverContext`)을 이 값으로 바꿔야 한다.
- 클리어·실패 판단(`DefaultGameRule.HasClearHealth`)은 여전히 게이지 종류로 갈린다. 전용 게이지의 클리어 조건은 세션의 `ModifyIsCleared`, `ModifyShouldFail`로 정한다.

## 5. 액티브 입력

- `GameplaySessionState.TriggerRuleAction()`: 플레이 중일 때만 동작. 게이지의 `HandleAction(시각)`과 규칙 세션의 `OnRuleAction(시각)`을 부른다. 듣는 쪽이 없으면 아무 일도 없다.
- 규칙 HUD는 `PlayRuleView.TriggerAction()`으로 부른다(게이지를 클릭해 회복하는 형태).
- **키보드 키는 묶지 않았다.** 키를 정하는 일은 레인 키 예약 목록(`GameSettings`)과 얽혀서 마스터 결정이 필요하다.
- 시각은 누른 프레임의 곡 시각이다. 레인 입력처럼 입력 시각 단위로 정밀하지 않다.

## 6. 실패 횟수 저장 (저장 형식 9)

마스터 결정(2026-12-16): 배포된 것이 없으니 이전 버전 호환은 걱정하지 않는다. 프로젝트 안의 것만 맞춘다.

- `LocalPlayerDataStore` 저장 형식 8 -> 9. 채보 기록(`charts[]`)에 `failCount` 추가. 8 이하 파일은 0으로 읽고 9로 저장한다. 9 파일에 값이 없거나 음수면 손상으로 본다(`bestLamp`와 같은 방식).
- 기본 규칙(바꾸기 쉬운 기본값): 곡+난이도 단위. 기록된 결과가 클리어가 아니면(게이지 실패, 또는 끝까지 갔지만 클리어 미달) +1, 클리어하면 0. 오토플레이는 기록 자체가 안 되므로 세지 않는다.
- **결과 화면까지 가지 않은 판(빠른 재시작, 중도 나가기)은 세지 않는다.** 결과가 저장소에 오지 않기 때문이다. 세려면 재시작 경로에서 따로 기록해야 한다.
- 읽기: `LocalPlayerDataStore.GetFailCount(musicId, difficultyId)`, `AppRoot.GetFailCount(...)`. 아직 이 값을 쓰는 규칙은 없다.
- **주의: 9로 저장된 파일은 형식 8 코드(다른 worktree, main의 이전 커밋)가 읽지 못한다.** 그쪽에서 Unity를 돌리면 저장 불러오기 오류가 난다. 아래 초기화 메뉴로 지우면 된다.

## 7. 저장 초기화 메뉴

- `Assets/Editor/PlayerDataResetMenu.cs`. 메뉴 REmind > Player Data.
  - Reset Play Save (All Progress): `player-progress-v1.json`과 `.bak`, `.tmp` 삭제. 기록, 구매, 해금, 캐릭터, 재화, 스토리, 실패 횟수 전부.
  - Reset Player Settings: `player-settings-v1.json`과 `.bak`, `.tmp` 삭제.
  - Open Save Folder.
- 확인창이 뜨고, 플레이 모드 중에는 초기화 항목이 비활성이다(실행 중인 게임이 메모리의 값을 다시 써 버리므로).
- 저장 폴더는 같은 PC에 설치한 Game 빌드와 공유한다. 지우면 빌드도 처음 상태가 된다.
- 파일 이름 상수 `LocalPlayerDataStore.DefaultFileName`을 만들어 `AppRoot`와 메뉴가 같이 쓴다.
- 미검증: 메뉴를 실제로 눌러 보지 않았다(컴파일만 확인).

## 8. 게이지 수동 조정 (테스트용)

- 게이지 값은 `Game` 씬 `Core System` 오브젝트의 `GameplaySessionState`가 가진 `PlayGauge` 안에 있다. Inspector에 값 칸은 없다(`CurrentHealth`는 표시용 복사본이라 그것만 바꾸면 다음 판정에서 되돌아간다).
- `GaugeDebugKeys`(에디터와 개발 빌드에서만 `GameplaySessionState`가 자동으로 붙임): Page Up +10, Page Down -10. 컴포넌트 우클릭 메뉴에 Raise / Lower / Fill. 한 번에 움직이는 양은 `step` 칸.
- `PlayGauge.DebugAdd`, `GameplaySessionState.DebugAddHealth`. 판정을 거치지 않으므로 0으로 내려도 그것만으로는 실패하지 않는다.
- **미검증:** 추가할 때 마스터의 Unity Editor가 열려 있어서 batch 테스트를 돌리지 못했다. 컴파일과 새 테스트 `DebugGaugeChangeSurvivesTheNextJudgement`는 미실행이다.

## Done

- 위 1~8절이 한 일이다.

## 하지 않은 것 (마스터 결정 필요)

- 액션 키 묶기.
- 실제 기믹 에셋과 수치.

## 검증

- EditMode 전체(마지막 실행 15:34, 실패 횟수와 초기화 메뉴 포함): 726개 중 725 통과. 실패 1개는 의도된 빈 채보. 새 테스트 `PlayRuleTests` 10개, 저장소 테스트 4개.
- 납치 스모크(`TAKEOVER_SMOKE_PASSED`), 기존 플레이 스모크(`GAME_PLAYMODE_SMOKE_PASSED`) 통과. 6, 7번까지 넣은 뒤 다시 돌린 결과다.
- 단계별 실행 기록: 1단계 716/717, 2·3단계 719/720, 4단계 720/721. 실패 1개는 항상 의도된 빈 채보.

## 미검증

- 화면. 셰이더를 고친 뒤 노트가 평소처럼 보이는지 눈으로 본 적 없다. batch 로그에 셰이더 오류는 없었다.
- 노트 사라짐이 실제로 어떻게 보이는지, 판정선 위치 가정이 맞는지.
- 규칙 연출 프리팹이 실제 씬에서 뜨는 모습(테스트는 생성과 view 전달만 확인).
- 실제 입력으로 하는 플레이.

## Next

- 마스터: Unity에서 한 판 쳐서 노트가 평소처럼 보이는지 확인.
- 첫 실제 규칙을 정하면 그 규칙 에셋을 만든다(수치 필요).

## Blockers

- 없음. 결정이 필요한 것은 "하지 않은 것"에 있다.
