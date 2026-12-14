---
owner: claude
status: review
branch: main
updated: 2026-12-14
---

# 롱노트 구간/틱 판정

롱노트를 지점(Start/Mid/End) 사이 구간 하나로 판정하던 것을, 16분음표 틱 단위로 나눠 판정한다. 놓쳤다가 다시 잡으면 남은 부분이 점수를 받는다.

## Done

- 마스터 확정(2026-12-14): 틱 간격 = 16분음표, 틱 비중 = 탭의 1/4.
- 공용 규칙 `LongNoteTickRule`(ChartCore): `TicksPerBeat = 4`, `TickWeight = 0.25`. Hold와 LongScratch만 틱이 있다. 틱은 각 지점에서 시작해 다음 지점 전까지, 채보 위치 기준(BPM 변화 반영).
- `PlayableJudgementSession`: 지점 + 틱 = 체크포인트. 체크포인트마다 결과 1개.
  - Start(또는 Mid 재합류) 등급은 첫 체크포인트 하나에만 쓰이고, 이후 유지한 틱은 Perfect+.
  - 다시 잡은 토막 하나는 Miss(`RecoveredGrade`), 그 다음 틱부터 점수. Start를 놓치고 늦게 잡아도 손해가 0이 되지 않게 하려는 것이다.
  - 지점 입력 창이 열려 있고 press가 없으면 그 창 안의 틱은 창이 닫힐 때까지 기다린다(빠른 BPM의 늦은 Start press 보호).
  - End 창 안에서 일찍 떼면 남은 틱은 유지한 것으로 처리. End release 판정은 기존 그대로다.
  - 같은 시각이면 틱이 입력보다 먼저 확정.
  - `ProcessAutomatic`이 bool을 돌려준다. 틱만 처리했으면 false이고, 이때 `NoteJudgementSystem`과 `ManualTestPlayScene`은 "늦은 입력 폐기" 기준 시각을 올리지 않는다. 올리면 롱을 누르는 동안 125ms(120BPM)마다 기준이 올라가 다른 레인 입력까지 버려진다.
- 결과에 `IsTick`, `Weight` 추가(`ChartJudgementResolution`, `NoteJudgementEvent`).
- 개수와 가중치: `JudgementUnitCount`는 틱 포함 결과 개수, 새 `JudgementWeightTotal`은 가중치 합.
- Game: `GameplaySessionState`가 점수를 `MaxScore / 가중치 합 × 가중치`로 계산. 게이지는 `GameRule.ApplyHealthDelta(..., weight)`, `ApplyStormJudgement(..., weight)`, `StormGauge.TakeJudgementDelta(..., weight)`로 틱 비중을 반영(폭풍 Miss 관성도 같은 비중). 게이지 노트 수 보정은 가중치 합을 반올림한 수를 쓴다.
- 표시: 틱에는 타격음, 타이밍 표시, 레인 히트 이펙트를 내지 않는다. 콤보와 판정 개수는 틱도 1씩 센다.
- 테스트: `PlayableJudgementSessionTests` 기존 롱 테스트를 틱 규칙에 맞게 고치고 7개 추가. `CenterHoldJudgementTests` 3개, `CenterKnobGamePipelineTests`, `REmindBaselineChecks`(3구간 Long Scratch: 결과 24개, 가중치 8.25), `ManualTestPlaySmoke`(판정 개수를 채보의 `JudgementUnitCount`와 비교) 갱신. `StormGaugeTests`, `NormalGaugeNoteScaleTests`에 가중치 테스트 1개씩 추가.
- 검증: ChartCore 소스와 ChartCore 테스트만 Unity 밖(.NET 8 + NUnit)에서 컴파일·실행, 158개 모두 통과.
- 문서: `Assets/Docs/RhythmSystem.md` 6.1절과 10절, `TASKS.md` 맨 위 현황 절(이력 표와 "롱노트 후속").

## Next

- 2026-12-14 12:07 마스터 PC: 이 변경이 들어간 로컬 `main` 작업 폴더에서 EditMode 635개 중 634 통과(실패 1개는 의도된 빈 채보). 변경은 로컬 `main` 작업 폴더에 미커밋으로 있다. 12-14 원격 조회 결과 브랜치는 `main` 하나다.
- **미검증(Unity 필요):** 두 빌드, 실제 플레이.
- 기존 테스트의 기대값이 바뀐 곳(규칙 변경에 따른 것): 늦은 Start/Mid 등급이 구간 끝이 아니라 첫 틱에 들어간다, 다시 잡은 롱의 End가 Miss가 아니다.
- 실플레이로 볼 것: 롱을 누르는 동안 콤보가 16분마다 오르는 느낌, 틱에 이펙트가 없는 것이 허전한지, 떼었다 다시 잡을 때 Miss 1개가 적당한지.
- 미결정: 틱 유지 중 이펙트(누르는 중 이펙트), 고BPM에서 틱 간격을 넓힐지, End release 판정을 계속 둘지.
- ChartMaker 자동 Preview(`ChartTestPlay`)는 `JudgementTargets`만 쓰므로 틱을 표시하지 않는다.
- 결과 화면의 판정 개수는 틱을 포함한다. 롱이 많은 채보는 Perfect+ 개수가 크게 늘어난다.

## Blockers

- 없음
