# Rhythm System

> 상태: 현행 코드의 시간·입력·판정 계약
> 검토 기준: 2026-09-29, Unity 6000.3.15f1
> Floor 좌우 이행/Knob 경로/Camera 범위 대조: 2026-10-23.
> 화면 보정·타이밍 표시·게이지 절 추가: 2026-12-10.
> 2026-12-14 롱노트 틱과 폭풍 게이지 반영. EditMode 결과와 실플레이 검수 범위는 [TASKS.md](TASKS.md) 참조.
> 구현 변경 시 관련 공용·Game 테스트와 이 문서를 함께 갱신한다.

## 1. 적용 범위와 원본

시간·노트 구간 lifecycle은 `REmind.ChartCore`, 노트/Scratch 의미는
`REmind.NoteRules`가 소유한다. Game의 `NoteJudgementSystem`은 입력·Effect 순서와
`GameRule`을 공용 `PlayableJudgementSession`에 연결한다.
ChartMaker의 자동 Preview는 같은 Snapshot의 target을 사용한다.

판정 시간 창은 `NoteJudgeWindowProfile`과 `GameRuleConfig`를 확인한다.
이 문서는 기본 규칙을 설명하며 RuleModifier가 적용된 결과를 별도 고정값으로
중복 구현하지 않는다. 테스트 통과 이력과 실제 플레이 검수는 [TASKS.md](TASKS.md)에 둔다.

## 2. 레인과 입력

| 판정 레인 | 의미 | 기본 키 | Input System 경로 |
| --- | --- | --- | --- |
| 0~3 | Main 1~4 | Z / X / C / V | `<Keyboard>/z`, `x`, `c`, `v` |
| 4~7 | AirMain 1~4 | M / , / . / / | `<Keyboard>/m`, `comma`, `period`, `slash` |
| 8~9 | Ground Left/Right (Scratch) | Left Shift / Right Shift | `<Keyboard>/leftShift`, `rightShift` |
| 10 | 이전 중앙 입력 호환용, 새 판정 노트 없음 | 기존 저장 키만 보존 | `<Keyboard>/space` |

표의 생략된 경로도 모두 `<Keyboard>/` 접두사를 사용한다.
AirMain에는 단일 판정 노트만 두고 Air Long을 지원하지 않는다.
키 바인딩은 채보가 아니라 Game의 `GameSettings`에 저장한다.
중복 키 배정을 거부하고 Game 진입 시 입력 액션의 런타임 복제본에 적용한다.
ChartMaker 키 설정에는 영향을 주지 않는다.

기존 중앙 Floor 단타/롱은 공용 정규화에서 왼쪽 Scratch/LongScratch로 옮긴다.
새 Floor는 레인 `8/9`의 독립 키를 사용하며 Space를 양쪽으로 확장하지 않는다.
Knob는 표시 경로이며 어떤 입력도 소비하지 않는다. `CentralTapSpace`와 저장 키는
호환용으로 남지만 새 좌우 Floor에는 효과가 없다. Settings는 미사용으로 안내하고
기존 ON 값을 끄는 것만 허용하며 새 ON 선택은 제공하지 않는다.

`RhythmInputRouter`는 `Rhythm/Lane01~Lane10`과 활성화된 `CentralTapSpace`의 performed/canceled에서 레인,
원래 `context.time`, press/release를 복사한다. `NoteJudgementSystem`이 sequence를
부여하고 chart time·sequence 순서로 정렬한다. 콜백 수신 프레임 시각으로 대체하지 않는다.
아래에서 **양입력은 누름(press), 음입력은 뗌(release)**을 뜻하며 두 키 동시 입력을
뜻하지 않는다.

## 3. 시간과 편집 좌표

- DSP 절대 시각과 Input System 이벤트 시각은 초 단위 `double`이다.
- 곡 시간 `SongTimeMs`, 채보 시간 `ChartTimeMs`, 판정 오차는 밀리초 단위 `double`이다.
- 편집 위치는 한 마디 4800 정수 units다. `TimingMap`이 BPM 구간별 chart time을
  컴파일하며 소수 밀리초를 보존한다. `.rd` 노트를 정수 `timeMs`로 반올림해 저장하지 않는다.
- `ScrollMap`의 Line Speed는 표시용 FloorPosition만 변경한다. BPM은 편집 위치의
  판정 시각을 바꾸므로 BPM 변경과 Line Speed 변경은 같은 의미가 아니다.

`GamePlay`는 `DspSongClock`을 사용한다.

```text
SongTimeMs = OriginSongTimeMs + (dspTime - OriginDspTime) * 1000
```

새 Play/Restart 및 Resume 예약마다 DSP/Input System 시계 차이를 기록하고
`AudioSource.PlayScheduled`를 호출한다. 코드의 예약 여유 기본값은 0.2초이며
직렬화 설정이 우선한다. 시작 예약 시각에 도달하기 전 실제 입력은 받지 않는다.
BPM이나 화면 프레임 이동량으로 DSP 시계를 수정하지 않는다.

## 4. 보정값의 부호

```text
chartOffsetMs = -musicStartCorrectionMs
inputDspTime = inputEventTime + InputTimeToDspOffset
inputSongTimeMs = DspSongClock.SongTimeMsAt(inputDspTime)
inputChartTimeMs = inputSongTimeMs - chartOffsetMs
deltaMs = inputChartTimeMs - userOffsetMs - targetChartTimeMs
```

| 값 | 소유자 | 양수의 의미 |
| --- | --- | --- |
| `musicStartCorrectionMs` | 제작용 `.rd` | 같은 song time에서 chart time을 앞쪽으로 진행시킨다. 노트의 대응 오디오 시각은 빨라진다. |
| `chartOffsetMs` | 내보낸 Runtime Package | `song = chart + offset`. 노트의 대응 오디오 시각이 늦어진다. |
| `userOffsetMs` | Game 사용자 설정 | 계산에서 입력 시각을 그만큼 빼므로 입력을 더 이르게 평가한다. |
| `visualOffsetMs` (화면 보정) | Game 사용자 설정 `GameSettings` | 화면(카메라·경로)만 옮긴다. 범위 ±200ms. 판정 계산에는 들어가지 않는다. |

예: 목표 chart time 1000ms, chartOffset 0, 입력 song time 1020ms,
사용자 보정 +20ms이면 delta는 0이다. delta가 음수면 Early, 양수면 Late다.
설정 UI의 판정 보정은 -200~+200ms이며 5ms 단위로 조절한다.
이전 초안의 “양수 User Offset은 입력을 늦춘다”는 설명은 현행 코드와 반대다.

노트 속도(`noteSpeed` 1~20, 기본 7.5)와 타이밍 표시(`timingDisplay` Off / EarlyLate / Milliseconds,
기본 EarlyLate)는 표시만 바꾸며 판정에 영향이 없다. 노트 속도·판정 보정·레인 키는 곡 진입 때 읽으므로
일시정지 중에 바꾸면 다음 곡부터 반영된다.

## 5. 판정 창과 후보 선택

기본 판정 창은 `JudgeWindows(40, 80, 130, 175)`이다(2026-12-08 마스터 확정).
코드 기본값 `JudgeWindows.Default`(`Assets/Scripts/Common`)와
`Assets/GameRules/JudgementWindows/*.asset`의 노트 종류별 값이 모두 이 수치이며,
Game과 ChartMaker Manual Test Play가 같은 에셋을 사용한다.

| 대상 | 입력 허용 창 | 결과 |
| --- | --- | --- |
| 일반 단일 노트, Hold 지점 | 절대 오차 ≤40ms | Perfect+ |
| 같은 대상 | 40ms < 절대 오차 ≤80ms | Perfect |
| 같은 대상 | 80ms < 절대 오차 ≤130ms | Great |
| 같은 대상 | 130ms < 절대 오차 ≤175ms | Miss (입력이 지점을 소비) |
| Long Scratch Start | 절대 오차 ≤130ms | Perfect+ |
| Long Scratch Start | 130ms < 절대 오차 ≤175ms | Miss |
| Long Scratch Mid의 합류 입력 | 절대 오차 ≤100ms | Perfect+ |
| Long Scratch End의 release | 절대 오차 ≤75ms | Perfect+ |

Long Scratch Start는 일반 입력의 창과 보정 규칙을 거쳐 성공 등급을 Perfect+로 통일한다.
Mid/End는 `NoteJudgeWindowProfile`의
`longScratchMidPerfectMs`/`longScratchEndPerfectMs`만 사용하며 창 밖은 판정 없음이다.
Good·Bad 등급은 현행 enum(`None, PerfectPlus, Perfect, Great, Miss`)에 없다.
175ms 밖의 입력은 해당 지점을 소비하지 않는다. 여기서 “간접 판정”은 같은 레인의
80ms 밖~175ms 입력(Great 또는 Miss)을 뜻한다. 등급별 점수·체력 변화는 `GameRule`이 정한다.

단일 노트 미입력은 target + userOffset + MissWindow를 **넘은** 시각에 Miss다.
기존 Hold/LongScratch 마지막 End 미입력도 해당 End 창을 넘으면 Miss다. 코드에서는 strictly outside를
표현하기 위해 0.000001ms를 더한다. 정확한 마감 시각에는 입력이 먼저 처리된다.
이전 CenterHold도 왼쪽 LongScratch로 변환한 뒤 End 입력을 판정한다.

공용 세션은 Snapshot의 노트 순서(시작 시각, ID)로 같은 레인의 유효 후보를 찾는다.
현행 알고리즘을 “절대 오차가 가장 작은 노트를 검색”하는 것으로 설명하지 않는다.
하나의 press는 최초로 소비된 노트/합류 지점에서 처리를 끝낸다. 기존 레인 `0`~`9`의 같은
레인·같은 시각 중복 시작은 컴파일러가 거부한다. 중앙 Floor 이행 충돌은 원본 보존 오류로
처리한다. Maker codec의 롱 내부 단타 제한은 Core의 허용 범위와 구분하며 [ChartFormat.md](ChartFormat.md)
18.3절을 따른다. Knob 경로에는 판정 레인 충돌을 적용하지 않는다.

## 6. Long / Scratch lifecycle

### 6.1 기존 Hold / LongScratch

단일 Tap·Scratch·Air는 해당 레인의 press로 처리한다. 기존 Hold/LongScratch는 순서 있는
Start/Mid/End 지점과 그 사이 구간을 가진다. Long Tap(Hold)은 Start/End,
Long Scratch는 0개 이상의 Mid를 포함한다.

지점 사이에는 **틱**이 있다(`LongNoteTickRule`, Game과 ChartMaker 공용). 틱은 각 지점에서
16분음표(박의 1/4, `TicksPerBeat = 4`) 간격으로 다음 지점 전까지 놓이며, 채보 위치 기준이라
BPM 변화를 따른다. 다음 지점과 겹치는 위치에는 틱을 두지 않는다. 지점과 틱을 합쳐
**체크포인트**라 하고, 체크포인트마다 그 직전 토막의 결과가 1개 나온다.
2박 길이 Hold는 틱 7개 + End 1개 = 결과 8개다.

- Start press가 유효하면 유지 상태에 합류하고 입력 등급을 보관한다. 이 등급은
  **첫 체크포인트 하나**의 결과가 되고, 그 뒤 유지한 틱은 Perfect+다.
- 틱에는 입력 창이 없다. 틱 시각에 유지 중이면 성공, 아니면 Miss다. 틱의 판정 오차는 0으로 보고한다.
- Long Scratch Mid도 유지 상태로 앞 토막을 확정한다. 놓친 토막은 Miss이며
  Mid 창(±100ms) 안의 새 press로 이후에 재합류할 수 있다. 이 press의 등급도 다음 체크포인트 하나에만 쓰인다.
- 놓쳤거나 중간에 뗀 롱은 다음 체크포인트 전의 새 press로 다시 잡을 수 있다. **다시 잡은
  토막 하나는 Miss**이고 그 다음 틱부터 다시 점수를 받는다(Start를 놓쳐도 손해가 없게 되는 것을 막는다).
  다른 노트가 소비하는 press는 다시 잡기에 쓰지 않는다.
- 지점의 입력 창이 아직 열려 있고 press가 없었다면, 그 창 안에 든 틱은 창이 닫힐 때까지
  Miss로 확정하지 않는다. 빠른 BPM에서 늦지만 유효한 Start press가 틱을 잃지 않게 한다.
- 마지막 End는 유효 창 안의 release로 끝낸다. End 창 안에서 일찍 뗐다면 그 사이에 남은 틱은
  유지한 것으로 처리한다. 범위 밖 release는 유지 상태를 끊는다.
- 마지막 토막은 직전 등급과 End 등급 중 낮은 결과를 사용한다. End release가 없으면 End는 Miss다.
- 같은 시각이면 틱이 입력보다 먼저 확정된다(Mid/End는 기존대로 입력이 먼저다).
- 틱 결과만 나온 자동 처리 시각은 "늦게 도착한 입력 폐기" 기준 시각(7절)을 올리지 않는다.
  틱은 입력을 소비하지 않으므로, 틱이 지난 뒤 도착한 조금 이른 시각의 입력도 그대로 받는다.

**가중치.** 틱 결과는 탭의 1/4(`LongNoteTickRule.TickWeight = 0.25`)만큼 점수와 게이지
(Normal, Special Hard, 폭풍, 폭풍 Miss 관성)를 움직인다. 지점 결과(Mid, End)와 단일 노트는 1이다.
16분 틱 4개(1박 유지) = 탭 1개다. 콤보와 판정 개수(결과 화면)는 틱도 1개씩 센다.
만점은 `PlayableChartSnapshot.JudgementWeightTotal`로 나누고, 게이지의 노트 수 보정은
이 값을 반올림한 수를 쓴다(0.5는 올림, 양수인 경우 최소 1). `JudgementUnitCount`는 결과 개수(틱 포함)다.
틱 간격·가중치는 2026-12-14 마스터 확정 값이다.

틱 결과에는 타격음, 타이밍 표시, 레인 히트 이펙트를 내지 않는다(`IsTick`).
- Auto Play는 같은 구간 경계를 자동 처리한다. Game은 Auto Play 결과를 진행 저장에서 제외한다.

표시는 세션의 `LongNoteHoldState`를 따른다. 유지 중인 몸통은 판정선에서 잘리고,
놓친 몸통은 어둡게 선을 조금 지나 사라진다(`PlayableChartView.UpdateLongBodies`).

이전 초안의 Hold “종료 90ms 전부터 자동 성공”과 “시작 실패면 모든 이후 구간 복구 불가”
규칙은 현행 구현 기준이 아니다. Scratch motion은 공용 경로/표시 데이터이며
`N/G/I/R`과 이동량의 파일 표현은 [ChartFormat.md](ChartFormat.md)에 둔다.

### 6.2 이전 중앙 Floor와 Knob 경로

CenterHold의 이전 양손 유지·자동 End 판정은 새 채보에서 사용하지 않는다.
기존 데이터는 좌측 LongScratch로 정규화되어 6.1절의 동일 키 Start/Mid/End 규칙을 따른다.
Knob는 Snapshot의 별도 경로이며 점수·콤보·체력과 판정 타깃 수에 포함하지 않는다.
경로의 좌표·기울기, Camera 우선 범위와 끝 시각 복귀는 [ChartFormat.md](ChartFormat.md)
18.3절을 따른다.

## 7. 한 프레임의 처리와 지연 입력

`NoteJudgementSystem.LateUpdate → ProcessFrame`은 다음 경계를 chart time으로 병합한다.

1. 가장 이른 Effect 예약 시각, 입력 시각, 자동 판정 시각을 선택한다.
2. 같은 시각은 **Effect order → 입력 sequence → 자동 판정/Miss** 순서다. 단, 입력으로 유지 상태를 바꾸기 전에 해당 시각까지 확정 가능한 틱을 처리한다(6.1절).
3. 대기 경계를 처리한 뒤 활성 Effect/Gimmick을 현재 프레임 시각으로 한 번 갱신한다.
4. finally의 프레임 완료 경계에서 Effect 전환 요청 등을 처리한다.

“현재까지의 모든 Effect를 먼저 실행한 뒤 과거 입력을 처리”하는 순서가 아니다.
시각 T의 규칙은 T보다 이른 입력에 소급하지 않는다. 프레임이 늦더라도 예약 시각과
실제 처리 시각을 구분한다.

다음 프레임에 늦게 전달된 입력도 원래 시각을 사용한다. 그 시각 이후에 이미 Effect나 입력 창을 닫는
자동 판정이 확정됐다면 되돌리지 않고 `DiscardedLateInputCount`에 기록한다. 틱만 처리한 경우는 제외한다.
임의로 오래 지연된 입력을 항상 복구한다고 보장하지 않는다. 시간 역행은 오류로 보고
세션 재시작이 필요하다.

## 8. Pause / Resume / Restart와 포커스

`GamePlay.Pause`는 곡 시각을 보존하고 AudioSource를 Stop한다. Resume은 보존 위치의
샘플에서 다시 예약하며 논리 시각이 샘플 반올림 때문에 역행하지 않도록 한다.
판정·Effect 세션은 Resume에 유지되고 성공한 Play/Restart에서 초기화/교체된다.
Resume 시 `BreakReleasedHolds`는 기존 Hold/LongScratch의 해당 레인 키가 놓였으면 유지 상태를 끊는다.
3초 재개 카운트다운이나 모든 키 해제 대기 기능이 있다고 가정하지 않는다.

ESC Pause/Resume에는 같은 프레임 중복 전환 차단이 있다. 세션 정리와 입력 대기열
관리는 앱 연결부의 실제 lifecycle을 따른다. 재시작·비활성화·실패 시 이전 세대의
callback이 새 세션을 변경하지 않아야 한다.

현재 `AppRoot.OnApplicationFocus/OnApplicationPause`는 오디오 음소거/백그라운드
설정을 적용한다. **포커스 이탈 자동 게임 Pause와는 다르다.** 자동 Pause·장치 변경 후
복구 정책은 제품 범위 결정 및 수동 검수 항목이며 구현 완료로 기록하지 않는다.

## 9. 검증과 남은 결정

자동 검사는 TimingMapTests, PlayableJudgementSessionTests, EffectRuntimeTests,
EffectBaselineTests 및 Editor 브리지에 있다. 소수 시각, 판정 경계, 지연 입력,
동일 시각 순서, Long 구간, Resume/Restart를 유지해야 한다.

실제 10키 동시 입력, 고스팅, 청음·보정 체감, 전체 길이 재생, 포커스 전환과
하드웨어 성능은 별도 검수다. 기본 판정 창은 위와 같이 확정되어 있으며,
입력 검사 화면·추가 입력 장치·포커스 정책 등의 출시 범위는
[ROADMAP.md](ROADMAP.md)의 D1에서 결정한다. 현재 검증 결과는 [TASKS.md](TASKS.md)를 따른다.

## 10. 판정 결과와 게이지

### 점수와 클리어 램프

점수 비중은 Perfect+ 100%, Perfect 99%, Great 50%, Miss 0%다. 6.1절의 틱 비중은 별도로 적용한다.
Long Scratch의 성공한 시작·유지·종료는 모두 Perfect+다. 놓친 토막과 다시 잡은 토막의 Miss는 유지한다.

랭크는 표시용 반올림 전 점수 비율로 정한다. 각 기준값을 포함하며 가장 높은 등급을 적용한다.

- SSS+ 100%, SSS 99.75%, SS+ 99.5%, SS 99%, S+ 98.5%, S 98%
- AA+ 97.5%, AA 97%, A+ 96%, A 95%
- 95% 미만은 기존 기준을 유지한다. B 80% 이상, C 70% 이상, D 70% 미만이다.

랭크와 램프는 독립적이다. 예를 들어 전부 Perfect로 완주하면 99%로 SS와 PM을 함께 얻는다.
기존 최고 기록의 랭크는 보존하고 최고 점수를 갱신할 때 새 기준의 랭크를 저장한다.

자동 플레이를 쓰지 않고 클리어한 결과에 다음 중 가장 높은 램프 하나를 부여한다.

| 순위 | 램프 | 조건 |
| --- | --- | --- |
| 5 | PM · Pure Memorized | 모든 판정이 Perfect+ 또는 Perfect인 완주. 전부 Perfect여도 PM이다. |
| 4 | AM · All Memorized | Miss 없이 Great가 1개 이상인 완주. |
| 3 | Hard · 빨강 | Hard, Special Hard 또는 Storm 클리어 |
| 2 | Normal · 파랑 | Normal 클리어 |
| 1 | Easy · 초록 | Easy 클리어 |

결과 화면은 이번 시도의 램프를 표시한다. 곡 선택은 곡·난이도별 최고 램프와 최고 점수에 해당하는 랭크를 표시한다.
점수와 램프는 독립적으로 갱신한다. 최고 점수를 갱신하지 않아도 램프가 올라갈 수 있다. [저장 이행](MusicContent.md) 참조.

### 게이지

판정 등급이 게이지에 주는 값은 `GameRuleConfig`(기본 에셋
`Assets/Settings/Gameplay/Rules/DefaultGameRuleConfig.asset`, 캐릭터 `gaugeRule`이 덮어씀)가 원본이다.
2026-12-15 기준으로 기본 에셋은 Normal이고 `non`도 기본 에셋을 쓴다. `StormGameRuleConfig.asset`은 폭풍 캐릭터용으로 남아 있고 아직 쓰는 캐릭터가 없다.
아래 보정용 노트 수는 6.1절의 가중치 합을 반올림한 값이다.

- **Normal:** 판정별 증감에 `기준 노트 수 / 채보 노트 수`를 곱한다. 기본 에셋의 기준 노트 수는 200이다
  (기준 노트 수 0이면 보정 없음). Special Hard와 폭풍은 이 값을 쓰지 않는다.
- **폭풍(`HealthGaugeType.Storm`):** 라이프 게이지 자리를 대체한다. 시작 100, 곡 끝에 0보다 크면 클리어.
  기준 채보는 노트 1000개·120초이며 노트 배율과 길이 배율(각 0.25~4)로 보정한다.
  - 시간 감소: 초당 0.75 (기준 길이에서 총 90)
  - 판정: Perfect+ +1.25, Perfect +1, Great +0.5, Miss -4.5, 체력 35 이하에서 Miss -2.5
  - Miss 관성: 반감기 800ms, k 0.5, 상한 ×3. 짧은 시간에 Miss가 이어지면 더 깎인다.
  - Game 씬의 `StormGaugeBar`는 폭풍 규칙일 때만 표시한다. 에디터·Development Build에서는 `F3`으로 디버그 수치를 전환한다.
  - 보정식과 임시 연결 해제 조건은 [폭풍 게이지 인수인계](../../handoff/storm-gauge.md)를 따른다.
- 롱노트 틱은 1/4 비중으로 게이지에 들어간다. 다시 잡은 틱 하나는 Miss다(6.1절).

