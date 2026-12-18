---
owner: claude
status: review
branch: main
updated: 2026-12-16
---

# 납치 전환 개선 (채보 지점, 음원 겹침, 이어받기)

담당: claude · 곡 목록 표. 미커밋. 앞선 기록은 [abduction-pattern.md](abduction-pattern.md).

마스터 요구(2026-12-16): 1) 채보의 Event Note와 연동 2) 음악 파일 변경 또는 덮어쓰기 3) 시스템은 새로 Init, 플레이어 눈에는 이어지게 4) 오디오 ms는 0부터, 판정·게이지·점수는 유지.

## Done

### 1. 채보 지점 납치 (Event Note)

- Shared 이펙트 `song.takeover`(`SongTakeoverEffect`, `Assets/Scripts/ChartCoreDomain/BuiltInChartEffects.cs`). 파라미터 없음. ChartMaker의 Effect Type 목록에 "Song takeover point"로 나온다.
- 채보는 지점만 표시한다. 대상 곡과 조건은 납치 에셋이 정한다. 이펙트는 기존 전환 통로(`IEffectTransitionService`)에 "대상 = 빈 문자열(앱이 정함), 난이도 = 지금 난이도"로 묻는다.
- Game 연결: `GameFlowController`가 `GameplayChartEffectController.CanTransitionTo` / `TransitionStopping` / `TransitionRequested`를 받는다. 이 통로는 전에는 Game에 연결돼 있지 않았다.
- 그 시각에 조건(게이지 등)이 맞으면 그 자리에서 넘어간다. 안 맞으면 곡이 이어지고, **그 판은 곡 끝에서 다시 검사하지 않는다.** 채보에 지점이 없으면 전처럼 곡 끝에서 검사한다.
- 전환은 이펙트 프레임 안에서 하지 않고 다음 Update에서 한다.
- 오토플레이는 넘어가지 않는다(기존 규칙).

### 2. 음원: 교체 + 겹쳐서 줄이기

- 덮어쓰기(한 파일로 잇기)는 하지 않았다. "오디오 ms 0부터"와 맞지 않는다.
- `GamePlay.ReleaseSongAsFadingTail(seconds)`: 재생 중이던 소스를 그대로 두어 소리가 끊기지 않게 하고, 새 AudioSource를 주 재생기로 바꾼다. 이전 곡은 지정 시간 동안 줄어든 뒤 멈춘다.
- 길이는 납치 에셋의 `Source Fade Out Seconds`. **기본 0 = 바로 끊김.** 수치는 마스터가 정한다. 채보 지점 납치에만 쓰인다(곡 끝 납치는 이전 곡이 이미 끝났다).
- 새 곡 시작에는 원래 있던 예약 지연(`schedulingLeadTimeSeconds`)이 그대로 있다.

### 3, 4. 시스템은 새로, 화면은 이어서

- 시계, 채보, 판정 대기열, 규칙 세션, 게이지 객체는 새 시도로 0부터 시작한다(기존 동작).
- 이어받는 것: 게이지 값(기존), 콤보(`GameplaySessionState.StartComboOverride`), 화면의 점수(HUD가 이전 곡 점수를 더해 표시).
- 판정 개수(Perfect+ 등)는 `GameFlowController`에 이어받은 값으로 보관만 한다. 게임 HUD에는 판정 개수 표시가 없어서 아직 쓰이는 곳이 없다.

## 임시로 정한 것 (마스터 결정 대기)

- **점수 기록은 A로 확정(마스터, 2026-12-16).** 저장 기록은 곡별이고 다음 곡의 기록에는 그 곡에서 얻은 점수만 들어간다. 게임 HUD와 결과 화면의 점수는 합산이다(`GameResultSnapshot.CarriedScore`, `DisplayScore`. 저장은 `Score`만 쓴다). 결과 화면의 랭크·정확도·판정 개수는 그 곡 것 그대로다(저장 기록과 같게).
- **곡 중간에 끊긴 원본 곡은 넘어간 순간까지의 점수와 플레이 횟수만 저장한다**(2026-12-16, `AppRoot.EndAttemptCutShort`, `LocalPlayerDataStore.RecordAndSaveCutShortResult`). 최고 점수(와 그 랭크)를 갱신하고 플레이 횟수를 1 올린다. 클리어 여부, 램프, 최대 콤보, 실패 횟수, 첫 클리어 보상은 건드리지 않는다. 코스 스테이지는 저장하지 않는다. 곡 끝 납치는 전처럼 원본 곡 결과를 온전히 저장한다. 17:39 batch 관련 테스트 100/100 통과(`LocalPlayerDataStoreTests.CutShortResultSavesScoreAndPlayButNoClearLampComboOrFailCount`).
- 다음 곡 기록의 최대 콤보에는 이어받은 콤보가 포함된다.

## 검증

- Editor가 열려 있어 batch 테스트를 돌리지 못했다. 16:31 Editor 컴파일에는 오류가 없었지만 그 뒤에 고친 부분(다음 Update로 미루는 처리, 새 테스트)은 컴파일도 미확인이다.
- 새 테스트(미실행): `EffectRuntimeTests.SongTakeoverPoint_AsksTheAppAndDoesNothingWhenDeclined`, `PlayRuleTests.StartComboOverrideCarriesTheComboIntoAFreshStart`.

- 2026-12-16 17:38 batch(Editor 닫힘), 관련 테스트만: 55/55 통과. 위 새 테스트 2종과 `ResultScenePresenterTests.Present_ShowsTheCarriedTakeoverScoreOnTopOfTheSongScore` 포함. EditMode 전체는 미실행(MCP로 돌리다 279/730에서 확인 중단, 그때까지 실패 0).

## 미검증 / 위험

- 결과 화면의 합산 점수를 실제 화면에서 본 적은 없다. 합산 점수는 100만을 넘을 수 있는데 랭크는 그 곡 점수 기준이라 어색해 보일 수 있다.
- 곡 중간에 끊긴 원본 곡의 저장 방식(아래)은 조정자가 A를 풀이해 정한 것이다. 마스터가 직접 확인한 것은 아니다.
- 끊긴 곡의 점수 저장이 실패하면 오류 로그만 남기고 다음 곡은 그대로 진행한다(그 판의 원본 곡 점수는 잃는다).

- 채보 지점 납치를 실제로 실행해 본 적이 없다. `song.takeover`가 들어간 채보가 아직 없다.
- 곡 중간에 대상 채보를 준비(읽기+컴파일)하므로 그 프레임이 끊길 수 있다. 음원은 미리 불러오지만 채보는 아니다.
- 음원 겹침의 실제 소리, 소스 교체 뒤 음량·믹서 설정.
- `.rmp.json` 실행 패키지에 `song.takeover`가 들어가는 경로(내보내기/읽기).

## Next

- 마스터: Lament Rain 채보에 Song takeover point를 하나 놓고 테스트. 점수 기록 방식 결정, 겹침 길이 결정.
- Unity를 닫은 뒤 EditMode 전체와 스모크 실행.

## Blockers

- 없음. 결정 대기와 미검증은 위 절에 있다.
