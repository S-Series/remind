# ReMind Architecture

> 상태: Living Target  
> 이 문서는 ReMind의 **장기 목표 아키텍처**를 정의한다.  
> 현재 코드 상태와 마이그레이션 세부사항은 [MIGRATION.md](MIGRATION.md)에서 관리한다.
> 검토: 2026-09-29. 현행 구현 설명과 장기 목표를 구분한다.

## 1. Architecture Goal

ReMind Game과 ReMind ChartMaker는 독립 Application이다.

둘은 서로 직접 의존하지 않고, 동일한 의미가 필요한 시스템을 Shared 영역을 통해 공유하는 구조를 지향한다.

```text
                    Shared Systems
                   /             \
                  /               \
          ReMind Game       ReMind ChartMaker
```

## 2. Main Boundaries

| 영역 | 책임 | 알면 안 되는 것 |
| --- | --- | --- |
| Shared Domain / Core | Chart 의미, 검증, 시간/위치 변환, 불변 Runtime 데이터, Effect·카메라·판정의 공통 규칙 | Unity Scene, Editor UI, 입력 장치, 계정/저장 진행 |
| Game Runtime | 실제 입력, GameRule 연결, 세션 진행, 콘텐츠/씬/오디오 구성 | ChartMaker UI와 편집 저장 모델 |
| ChartMaker Runtime | 편집, 저장/복구, Preview/Test Play, 제작자용 오류 표시 | Game의 계정, 해금, Player 전용 흐름 |
| Presentation | 공용 계산 결과를 Transform, Animator, UI, Audio에 표시 | 핵심 시간·판정·Effect 규칙의 재구현 |
| Data / Infrastructure | 파일 I/O, importer, 경로와 버전 관리, 앱별 로딩 | 실행 중 mutable session state |

Shared는 두 앱에서 우연히 재사용할 수 있는 모든 코드를 뜻하지 않는다. 두 앱에서
**같은 의미와 결과를 가져야 하는 계약**만 공용화한다. 앱별 표시기는 공용 결과를
소비하는 adapter로 둔다.

## 3. Chart Data Flow

곡별 폴더의 `SongData` 에셋(ScriptableObject)은 여러 난이도가 공유하는 곡 식별자, 제목, 아티스트,
음원, 선택 화면 미리듣기 구간, 공통 재킷 등 곡 카탈로그 정보를 소유한다.
곡 파일의 난이도 목록은 난이도/레벨, 채보 제작자와 채보 경로를 소유한다.
난이도별 채보는 BPM·박자·시간 보정, 노트와 Effect·연출 규칙을 소유한다.
재킷이 난이도마다 다르면 해당 `.rd`의 선택적 `jacketFile`로 지정한다.
지정하지 않으면 `<difficultyId>.jpg`를 먼저 찾고, 없으면 곡의 `art.jpg`를
사용한다. 난이도별 배경 metadata 확장은 별도 계약을 정한 뒤 도입하며,
플레이 결과·점수·즐겨찾기는 별도 사용자 저장 데이터다.
플레이어 음악 음량·판정 보정·Game 레인 키는 Game 전용 설정 데이터로
진행 기록과 분리한다. ChartMaker Preview는 이 플레이어 설정을 읽지 않는다.
동일 값의 복사본을 두 파일에 독립적으로 편집하지 않고, 필요할 때 검증된
실행 패키지로 조합한다.

목표 필드명은 약어 대신 의미를 드러내도록 한다.

| 소유 파일 | 필드명 | 의미 |
| --- | --- | --- |
| 곡 SongData | `musicId`, `title`, `artist`, `audioClip` | 곡 식별자와 공통 표시·음원 정보. 음원은 에셋 참조 |
| 곡 SongData | `musicVolumeMultiplier` | 곡 음악 볼륨 배수 `0`~`2`. 기본값 `1`은 AudioSource 볼륨 `0.5` |
| 곡 SongData | `previewStartMs`, `previewDurationMs` | 곡 선택 화면의 미리듣기 구간 |
| 곡 SongData | `jacket`, `jacketIllustrator` | 공통 재킷(에셋 참조)과 일러스트레이터 |
| 곡 SongData | `charts[].level*` | 난이도별 레벨. 숫자(1~20 + 소수 0~9) 또는 문자열 |
| 난이도별 채보 | `level`, `author`, `extraName` | 채보 제작자와 SongData 레벨의 초기값. `extraName`은 `Extra.rd`의 표시명 |
| 난이도별 채보 | `jacketFile` | 선택적 전용 재킷. 기본 `<difficultyId>.jpg`, 파일이 없으면 공통 재킷 사용 |
| 난이도별 채보 | `musicId`와 고정 파일명 | 곡 ID는 파일 내부, 난이도 ID는 `Easy.rd`·`Normal.rd`·`Hard.rd`·`Chaos.rd`·`Extra.rd` 파일명에서 결정 |
| 난이도별 채보 | `baseBpm`, `bpmChanges`, `musicStartCorrectionMs` | 채보의 시간 계산과 음원 정렬 |
| 난이도별 채보 | `backgroundId`, `backgroundLayerId`, `notes`, `eventDictionary` | 해당 채보의 노트·연출과 실행 규칙. Effect 파라미터도 `eventDictionary`에 포함 |

이 표는 목표 소유권과 이름이다. 고정 채보 파일명과 `level`·`author`·`extraName`은
현행 계약에 반영됐다. 나머지 목표 필드 중 `.rd`와 로더에 없는 필드는 이미 지원한다고
간주하지 않는다. 선택 화면의 BPM 표기는 채보의 시간 데이터에서 산출하며, 곡 파일에
독립된 BPM 원본을 중복 저장하지 않는다. 버전은 파일 계약마다 따로 관리한다.
현재 `.rd`는 `formatVersion`, Runtime Package는 `Version`을 쓴다.
현행 곡 목록 계약과 샘플의 파일 배치는 [MusicContent.md](MusicContent.md),
제작/실행 파일 계약은 [ChartFormat.md](ChartFormat.md)에 기록한다.

장기 개념 목표:

```text
Stored Chart Data
       ↓
Load / Validation
       ↓
Editable Representation (ChartMaker only)
       ↓
Compile
       ↓
Validated Runtime Package
       ↓
       ├─ ChartMaker Preview / Test
       └─ ReMind Game
```

현재 클래스명을 장기 계약으로 확정하지 않는다.

핵심 목표는 Game과 ChartMaker가 채보의 의미와 실행 규칙을 중복 구현하지 않는 것이다.

## 4. Shared Systems

현재 공용 경계로 검증된 책임:

- `ChartDocument` → `PlayableChartSnapshot` 컴파일과 기본 검증
- `TimingMap`, `ScrollMap`, `CameraMotionMap`의 chart time/position 계산
- Effect 정의, registry, parameter 의미 검증, `PreparedEffectPlan`
- 예약 시각 기반 `EffectRunner`와 세션 취소/정리 계약
- Camera Effect의 절대시간 easing과 additive offset 합성
- Preview용 제한된 상태·규칙 handle·전환 mailbox 계약
- Runtime chart package codec과 공용 Effect parameter decoder
- Note/Long/Scratch 지점·구간, `PlayableJudgementSession`의 입력/유지/재합류 lifecycle
- `REmind.NoteRules`의 NoteType과 Scratch motion/rules/path

추가 공용화 또는 제품 간 대조가 필요한 책임:

- Preview 수동 Test Play에 필요한 GameRule의 등급·수치·modifier 의미
- Camera Note/Scratch 공용 계산을 적용하는 앱별 lane/prefab/Transform의 화면 일치
- 현재 ChartHolder 편집 상태와 공용 ChartDocument 사이의 소유권 정리

후보를 곧바로 새 구현으로 만들지 않는다. 현재 ChartMaker와 Game 양쪽의 실제 사용
관계를 조사하고 Source of Truth를 정한 뒤 이동한다.

## 5. Application-specific Systems

### Floor 표시 좌표의 소유권 (2026-11-04)

`NoteFieldLayout.LaneX`는 Floor Left를 Main 1·2, Right를 Main 3·4 표시 좌표의 평균으로 계산한다.
현재 Game과 ChartMaker In-Game(오른쪽)은 ±10이며, Preview(왼쪽 편집 화면)는 ±7.5다.
전체 필드 반폭 20과 Knob 정규화 X의
변환 폭은 유지한다. Maker 배치·FloorRenderer와 Game의 Tap/Long 시작·끝·리본은 이 공용 좌표를
사용하고, 같은 깊이의 Knob 누적 이동량을 더한다. 채보 레인 8/9와 판정 입력 의미는 바뀌지 않는다.

### Knob 상대 이동과 누적 라인 거리 기반 관성 (2026-11-22)

`KnobPathMap`은 시간순 경로별 오프셋을 Snapshot 생성 시 계산한다. 각 경로 첫 저장 X를 빼고
앞선 경로들의 끝-시작 변화량을 더하므로 실제 Start는 직전 경로 끝에 이어지며 공백·종료 후 유지한다.
저장점 범위 [-1,1]은 유지하고 누적 실행 X에는 clamp를 적용하지 않는다.
`KnobPathView`는 같은 공용 오프셋과 `ScrollMap`으로 In-Game과 Game의 리본을 만든다.
ChartMaker는 리본 위치 Y에 배속을 적용하고, Game은 이미 배속이 적용된 Play Canvas 아래에
리본을 배치해 월드 두께를 보정한다. 왼쪽 Preview의 편집 좌표는 원래 저장 X이며 Start도
배치·드래그·방향키·팝업으로 수정한다.
기울기 입력은 가장 최근 완료된 경로의 실제 종료 X부터 현재 누적 실행 X까지의 거리다.
첫 기준 중심은 0이다. 목표는 `-10° × clamp(actualX - centerX, -1, 1)`이며
`roll'' + 8 roll' + 16 roll = 16 target`으로 안정된 평형에 수렴한다.
경로 종료마다 기준 중심만 종료 위치로 갱신하고 실제 라인 X를 유지한다. 기존 각도·각속도를
보존한 채 구동 거리가 0이 되어 중립으로 감쇠한다. 내부 Middle·Step은 중심을 바꾸지 않는다.
인접 경로는 이전 종료 중심을 먼저 갱신한다. 마지막 Step·길이 0 경로에는 추가 힘 충격이 없다.
`KnobPathMap`은 Start/Step, 64개 곡선 보간점, BPM 변경점과 힘 포화 경계를 구간으로 나눈다.
구간별 선형 구동 입력의 임계감쇠 해를 사용해 각도·각속도 기준값을 Snapshot 생성 시 계산하고,
조회 시 절대 채보 시각으로 평가한다. 별도 프레임 누적 상태가 없다.
Camera의 `[start,end)` 표시 우선과 yaw=-roll×0.25를 공용 `ChartPathPresentation`에서 적용한다.
Camera 종료 시 같은 시각의 Knob 관성을 사용한다. Game, In-Game 자동 재생과 Manual Test Play도
공용 결과를 적용한다.

### 과거 중앙 Floor / FloorLong / Knob 확장 경계 (2026-10-11)

기존 레인 `0`~`9`와 좌우 Scratch/Long Scratch는 보존하며, 별도 `CenterTap`/`CenterHold`/`Knob`을
중앙 레인 `10`에 추가한다. 제작 형식과 실행 패키지는 새 종류가 있을 때만 v2를 쓴다.
저장 필드와 위치 추적 규칙은 [ChartFormat.md](ChartFormat.md)의 18.3절을 따른다.

새 Floor 단타는 기존 `CenterTap`, FloorLong은 `CenterHold`다. Maker의 codec과 adapter는
`holdStart`/`holdEnd`를 실행용 Start/End 두 점으로 투영하며 미완성·순서 오류를 거부한다.
단타와 롱 Start의 같은 위치는 제작 경계에서, 같은 timestamp는 공용 컴파일러에서 거부한다.
롱 도중/End의 단타는 허용한다. 기존 좌우 채보는 읽기·편집·저장을 보존한다.
공용 `PlayableJudgementSession`은 새 Start Down, 중앙 입력의 합집합 유지, 같은 시각 키 교체와
End 자동 판정을 소유한다. 양수 시간의 해제 유예·재합류·tick은 없으며 Start 등급으로
점수 단위 한 개를 End에서 확정한다. Knob Step의 Down 우선 소비는 유지한다.
Game은 NoteType 규칙 문맥과 결과 집계를 연결하며 이 판정 규칙을 다시 구현하지 않는다.

Game/Maker의 중앙 Floor 끝점·롱 구간은 기존 Floor Mesh 프리팹과 재질을 공유한다.
`FloorNoteGeometry`는 Renderer bounds 기반 길이·클릭 영역 계산만 맡고 입력/판정을 알지 않는다.
이번 Floor 확장의 독립 검토 수정 후 Unity EditMode 전체 413/413, 집중 제품 소스 149/149,
수정 씬 연결 probe 2/2와 실행용 v2 패키지의 실제 Game 표시 생성 probe 2/2가 통과했다.
Game/ChartMaker 독립 빌드와 상대 제품 DLL 제외도 확인했다. 집중 실행 전체는 probe 오류로
151건 중 150통과·1실패였으며 이를 전체 성공으로 기록하지 않는다. 격리본은 설정·폰트 7개가
재직렬화되었고 이번 문서 갱신은 검증 후 수정이다. 실제 카메라 픽셀·물리 입력·곡 전체 재생·
최종 외관 승인은 미검수다. 세부 근거와 snapshot 차이는 [TASKS.md](TASKS.md) 및
[Floor 통합 보고서](../../Logs/IntegrationBaseline/20261011-center-floor/README.md)를 따른다.

ChartMaker는 Start/Middle 아이콘과 노드의 outgoing `curve`(Linear/Sin/Cos)를 저장한다.
Middle은 직전 노드와 연결하며 앞에 Start가 없으면 아이콘만 표시한다. adapter가 경로의
마지막 Middle을 실행용 End로 바꾸고 앞 노드의 곡선을 목적지 incoming 값으로 투영한다.
같은 줄의 Second Point는 가로 연결을 위한 Step이다. Tab은 곡선 종류를 순환하고,
Shift+Tab은 Start/Middle을 전환한다. 별도의 End 배치나 Finish 조작은 없다.

방향 Hold 모델을 위치 추적으로 교체했다. 공용 `ChartCompiler`는 목적지 지점의
`KnobInterpolation`(Linear/Step/Sin/Cos)과 판정 타깃을 만들고, `KnobPathEvaluator.TargetX`가
작성 position 보간을 논리 목표 X로 변환한다. `PlayableJudgementSession`과 내부
`KnobJudgementSession`은 플레이어 위치·입력 소비·보정·예약 결과를 소유한다.
일반 시작은 시작 위치로 초기화하되 유효한 시작 전 Step 이동이 있으면 그 위치를 유지한다.
`PlayerKnobX`와 `PlayerKnobNoteId`는 실제 논리 위치와 소유 경로를 노출한다. 유효한 조기 입력부터
소유 Knob을 지정하며 Reset 시 소유 ID를 null로 되돌린다. Game/Maker는 별도 이동 cursor나
방향 화살표를 생성하지 않는다.

논리 범위 ±2.5, 속도 5 units/s, 공간 허용·사선 보정 ±0.25, 체크 간격 100ms를 쓴다.
정상 위치 판정은 Perfect+, 실패는 Miss다. Step의 새 방향 Down ±80ms는 위치를 옮기고,
조기 입력은 직전 구간의 남은 판정만 원래 timestamp에 Perfect+로 확정하도록 예약한다.
과거 Miss나 다음 구간에 소급/일괄 보상하지 않는다. 이 입력은 Tap보다 먼저 소비한다.
예약은 해당 Knob의 직전 구간에만 적용하므로 조기 이동으로 벗어난 다른 Knob은 Miss가
될 수 있다. 다른 Knob까지 성공 보정을 확장하지 않는다.
이전 150ms/50ms 유예는 폐기하고 기존 Tap 창·Long Scratch End release는 유지한다.

Game 입력 adapter는 좌/우 논리 입력의 Down/Up·시각을 독립적으로 전달한다.
Space Tap은 기본 OFF인 Game 설정이며 ON일 때 중앙 Floor/FloorLong에 Space를 추가한다.
설정 변경은 다음 플레이부터 적용한다. Space는 노브 위치를 조작하지 않는다.
다른 레인에 Space가 할당돼 있으면 ON을
거부하고, ON 상태의 레인 키 변경에서도 Space 중복을 막는다. 설정 내부 버전은 3이며
v1/v2를 읽을 때 기존 값을 보존하고 Space Tap은 OFF로 이행한다.

공유 `KnobPathView`의 RibbonMesh와 Maker 아이콘 편집을 연결했다. Game/Maker 씬의
`knobPathMaterial`은 모두 `Assets/Art/Rendering/KnobDesignRibbon.mat`을 명시적으로 참조한다.
전달 Material을 공유하고 텍스처·색상을 덮어쓰지 않는다. 미지정 시 흰 fallback을 사용한다.
UV는 경로 전체 길이를 0~1로 사용하며, 곡선의 64개 고정 구간 계산은 표시와 판정이 공유한다.
경로 표시와 판정 계산을 분리하며 사용자 아트 교체는 표시 책임 안에서 진행한다.
ChartMaker 오른쪽 Knob Preview는 앞뒤 연장 없이 실제 경로와 아이콘 전체를
1/64마디 위로 평행 이동한다. 마디 위치 75단위를 기본 표시 2.5단위로 변환해
기존 ScrollMap 결과에 더한 뒤 Preview 배속을 적용한다. line-speed/BPM 경계에서
경로를 미래 위치로 재샘플하지 않으며 편집 줌은 이 오프셋에 관여하지 않는다.
표시 종료는 원래 note.EndTimeMs를 따르고, 편집 좌표·저장·판정·Game 표시는 바꾸지 않는다.
Game의 기존 좌우 위치 ±15와 중앙 Tap X=0은 유지한다. 이전 EditMode 299/299·두 제품
빌드·씬 probe는 방향 Hold 모델의 기록이며 새 위치 추적 모델의 검증 결과가 아니다.
2026-10-08 시작 전 Step 수정 후 고정 검증본의 집중 EditMode 87/87, 전체 316/316와 두 제품
빌드를 확인했다. 전체에는 시작 전 독립 probe 1개·Maker 경로 probe 1개·Game 표시 probe 2개가
포함된다. 이전 0/1 재현은 해결했고 당시 조기 이동 유지·Start/tick 예약과 실제 cursor를 검증했다.
이는 이후 Start/Middle·곡선·cursor 제거 및 2026-10-11 머테리얼 연결의 Unity 검증 기록이 아니다.
2026-10-11 최신 snapshot에서 집중 검사 89/89, Pause/Retry/실패 수명 검사 15/15,
격리 전용 계약 probe 3/3과 Game/ChartMaker 독립 빌드가 통과했다. 상대 제품 DLL은 제외했다.
저장·재열기·Preview/Game 동등성, Material 공유·cursor 부재·중복 없는 표시 재생성을 검사했고,
Game Main Camera의 1280×720 대표 경로 렌더에서 금색 Ribbon 표시를 확인했다.
최종 원본 대조의 1,954파일은 manifest와 일치했지만, 격리 Unity가 설정 5개를 자동 재직렬화한
뒤 빌드했으므로 원본 settings까지 완전히 일치한 빌드로 해석하지 않는다. 전체 suite와 실제 곡
플레이·물리 입력·청음·Pause/Retry UI·최종 외관 승인은 미검수다. 세부 파일·snapshot 범위와
검증 후 문서 수정은 [TASKS.md](TASKS.md) 및
[통합 보고서](../../Logs/IntegrationBaseline/20261011-knob-integration/README.md)를 따른다.

### Game

- Game 빌드는 `Bootstrap` 씬에서 시작한다. 하이어라키의 `AppRoot`만
  `DontDestroyOnLoad`로 유지하며 Home을 연다. 이 루트는 곡/난이도 선택처럼
  씬 사이의 선택·결과 요약과 로컬 플레이어 기록 저장소를 소유한다. 그 자식의
  `SceneTransitionController`는 Bootstrap→Home을 포함한 Game의 씬 이동을 맡는다.
  일반 이동에는 전환 연출이 없다(2026-12-15 제거). 씬을 비동기로 불러와 준비되면 바로 바꾸고,
  그동안 `IsTransitioning`으로 입력만 막는다. 곡 선택→Game만 곡 진입 창(`SongIntroOverlay`,
  AppRoot 자식)이 덮는다. 순서는 In → 덮인 뒤 로드 → Game이 `AppRoot.MarkSceneReady()`로
  준비를 알리고 최소 표시 시간이 지나면 Out → Out이 끝나야 `IsTransitioning`이 풀려 곡이 시작한다.
  순서 규칙은 순수 C# `CoverSequence`에 있다. `GameManager`, 채보·판정·Effect·오디오
  세션은 계속 Game 씬이 소유하고 씬 종료 시 정리한다.
  Bootstrap의 씬 전용 Canvas는 로고·문구·장식과 진행 표시를 보여준다.
  `BootstrapLoadingController`가 표시 시간을 마친 뒤 새 키·클릭·터치·게임패드
  버튼 입력을 기다린다. 입력을 받으면 `AppRoot.CompleteBootstrapLoading()`을
  호출해 기존 전환으로 Home을 연다.
- 실제 입력 장치와 입력 routing
- 공용 Runtime package를 세션에 게시하는 composition root
- 실제 `GameRule`, 체력·점수·콤보·실패/클리어 상태 adapter
- Game 전용 카메라/노트/이펙트/오디오 표시
- 곡 선택, 콘텐츠 로딩, 씬 전환, 결과와 영구 진행
- uGUI 메뉴는 씬에 배치한 `NavigationScope`와 `NavigationNode`로 선택 범위를
  정의한다. `MenuNavigationController`는 활성 범위와 선택 복원만 맡고,
  방향 이동·Submit은 `InputSystemUIInputModule`/`Selectable`에 맡긴다.
  실제 플레이 중 Pause 진입만 Gameplay 입력에서 처리한다.
- Settings는 별도 씬을 열지 않는다. 공용 `SettingsPopup.prefab` 인스턴스 하나를
  Bootstrap의 영속 `AppRoot` Canvas 아래에 두고 Home(Option 포함), Music Select
  (`O` 키·우상단 버튼), Game 일시정지(Settings 버튼)가 모두 `AppRoot.TryOpenSettings`로
  같은 팝업을 연다. 화면에 `MenuNavigationController`가 있으면 그 위에 모달 Scope를
  Push/Pop하고, 없으면(Music Select) 팝업 자신의 탐색 컨트롤러를 쓴다.
  팝업이 열린 동안과 닫힌 직후 1프레임은 `AppRoot.IsSettingsOpen`이 아래 화면의
  Esc·단축키를 막는다. 씬이 바뀌면 팝업과 탐색 참조를 정리한다.
  설정 행은 Prefab에 직접 배치하지 않는다. `GameSettingsItems`가 행 목록(분류·이름·
  설명·값 표시·변경 동작)을 데이터로 등록하고 팝업은 그 목록으로 행을 생성한다.
  새 설정은 이 목록에 한 항목을 추가해 만든다.
  설정 값·검증·버전 이행은 `GameSettings`가 소유하고, 저장 위치는
  `IGameSettingsStorage` 뒤에 둔다(현재 `LocalFileGameSettingsStorage`). 나중에
  클라우드 저장으로 바꿀 때는 저장소 구현만 교체한다.
  이전 `SettingsOverlay.prefab`·`SettingsMenuController`와 Settings 씬은 제거했다.
- Character 선택 화면은 `CharacterOverlay.prefab`으로 Bootstrap의 영속 `AppRoot`
  Canvas 아래에 둔다. Home의 Character 버튼은 현재 메뉴 탐색 범위 위에 모달
  Scope를 연다. 두 모달의 `OverlayPresentation`은 비축척 시간으로 패널의
  alpha/scale Intro·Outro를 진행한다. Intro 동안 모달 입력을 막고 Outro가 끝난
  뒤 Home Scope와 선택을 복원하며, 씬 이동 시 진행 중 표시와 탐색 참조를 정리한다.
  `CharacterCatalog`는 Game 전용 정의 ID·버전·게이지·raw stat을
  소유하고, `LocalPlayerDataStore` v2는 보유·장착 ID를 곡 기록/즐겨찾기와 함께
  저장한다. 오버레이의 카드 선택은 미리보기만 바꾸며 닫기는 장착을 바꾸지 않는다.
  BEGIN은 보유·정의·저장 성공을 확인한 뒤 장착하고 오버레이를 닫는다. 최초
  NON 지급과 잘못된 장착 ID 복구는 저장소와 카탈로그 경계에서 처리한다. 기존
  기존 Character 씬은 제거했다.
  NON의 월드 해금·통상 재화·히든 해금 raw stat 50과 basis 50은 중립 배율 100%를
  뜻하는 조정 가능한 개발값이다. 네 번째 stat은 미정이며 스킬·성장·실제 지급은
  아직 연결하지 않았다. 기본 Normal은 시작 0/최대 100이고 `non`이 이 기본 에셋을 쓴다.
  `StormGameRuleConfig.asset`(시작 100)은 폭풍 캐릭터용으로 남겨 두었고 지금은 어떤 캐릭터도 쓰지 않는다.
  플레이 규칙(2026-12-16): `GameRuleConfig.playRules`에 `PlayRuleDefinition`(추상 에셋)을 넣으면 그 config로 시작하는 판에 적용된다.
  규칙 하나가 판정·체력 수정자와 판정 확정 통지(`PlayRuleSession`), 준비 단계 채보 변형(Shared의 `IChartTransform`),
  연출·HUD 프리팹(`PlayRuleView`를 읽기만 함), 전용 게이지(`PlayGauge`), 액션 입력을 내놓을 수 있다.
  에셋에는 상태를 두지 않고 판마다 세션과 게이지를 새로 만든다. 게이지는 `GameplaySessionState`가 `PlayGauge`로만 다루며
  내장은 `LifeGauge`(Normal·Easy·Hard·Special Hard)와 `StormPlayGauge`다. 자세한 것은 `handoff/rule-structure.md`.
  Normal의 보정 기준은 200이며 분모는 틱 가중치를 반영한 노트 수다. [게이지 규칙](RhythmSystem.md#10-판정-결과와-게이지) 참조.
- Home의 MUSIC 버튼은 하이어라키에 저장된 `MusicSelect` 곡 선택 화면을 연다.
  Play를 누르면 선택한 곡·난이도와 현재 장착한 캐릭터의 정의·게이지 규칙을
  `AppRoot`에 기록하고 Game 씬으로
  이동한다. Music Select→Game에서는 흰 결정 연출이 화면을 덮은 뒤 Game을
  로드하고, 새 씬 위에서 흰 화면을 걷는다. 전환 중
  중복 Play와 Music Select의 ESC 복귀를 막는다. Game 씬은
  `MusicCatalog`에서 해당 ID의 검증된 실행 패키지와 음원을
  찾아 패키지 ID를 다시 확인한 뒤 세션을 준비한다. 음원 로드가 끝나고
  `AppRoot.IsTransitioning`이 해제되면 한 번만 재생을 시작한다. 재생 준비 오류,
  Effect 실행 오류, 필수 Effect·판정 구성요소의 비정상 중단은 해당 시도를
  무효화하고 Game 오류 화면으로 이동한다. 오류 화면에서 Music Select로 복귀할
  수 있으며 이 오류 시도는 결과·진행 저장을 만들지 않는다. 정상 규칙에 따른
  플레이 실패 결과는 별도의 종료 경계로 처리한다.
  패키지와 재생 세션은 Game 씬이
  소유하며 `AppRoot`에는 남기지 않는다. Game에서 나가면 `MusicSelect`로 복귀한다.
  플레이 종료 시 Game은 세션의 점수·판정·콤보와 GameRule의 랭크를 불변 결과
  요약으로 확정한다. `AppRoot`는 이 요약을 Result 씬으로 한 번 전달하고 즉시
  비운다. Result 씬은 곡 카탈로그에서 제목·아티스트·재킷·난이도를 읽어 표시한다.
  곡·난이도별 최고 점수, 클리어 이력, 플레이 횟수, 최고 콤보와 곡 즐겨찾기는
  Game 전용 로컬 JSON에 저장한다. v1~v7의 기존 데이터를 보존해 v8(읽은 이야기 ID 추가)로 읽고,
  최고 점수와 최고 램프는 곡·난이도별로 독립 갱신한다.
  시도 ID가 있는 결과는 `settlements`로 중복 정산을 막는다. 미지원 미래 버전이나 복구 불가 저장은
  새 빈 데이터로 덮어쓰지 않고 시작 오류를 표시한다. Music Select는 최고 점수·즐겨찾기를,
  Result는 확정된 결과와 저장된 진행 기록을 읽는다. Auto Play는 진행에 반영하지
  않는다. 클리어하면 그 곡의 해당 난이도와 그 아래 난이도(Easy·Normal·Hard·Chaos, 각 한 번)의 기억 조각을 1개씩 지급한다(기록·해금과 함께 저장, Extra 제외). 조각은 쓰지 않고 누적 개수만 본다.
  v1~v4의 클리어 이력은 인벤토리 잔액으로 한 번 이행하며, v5부터 보유 수량은
  저장된 잔액을 읽는다. `AppRoot`의 소비 API는 같은 저장소를 사용한다.
  Result는 첫 클리어 보상만 표시하고 곡별 서사는 숨긴다.
  기존 `Music` 임시 씬은 제거했고 Home의 MUSIC 버튼은 `MusicSelect`를 연다.

- 해금 도전 선택은 Game 전용 `MusicUnlockLibrary`가 맡는다. Bootstrap의
  `AppRoot.musicUnlockLibrary`는 `Assets/Data/Music Unlock/MusicUnlockLibrary.asset`을
  참조하고, 라이브러리의 `entries`에는 곡별 `Config.asset`을 명시적으로 등록한다.
  2026-12-17부터 designant는 곡 스크립트(`SongScript`, lament_rain의 `NextMusicId`)로 열리고
  `entries`는 비어 있다(자세한 규칙은 `MusicContent.md`). 곡 스크립트가 다음 곡으로 지목한 곡의
  잠긴 난이도 직접 시작은 `AppRoot`가 막는다. 실제 선택 곡·난이도와
  대상 곡의 선택 난이도 해금 여부로 후보를 정하며, 둘 이상 맞으면 기존 시작 오류
  안내로 차단한다. 등록 순서는 우선순위가 아니다. null·중복 Config·잘못된 규칙과
  등록된 대상의 잠긴 난이도 직접 시작도 차단한다. 미연결/빈 라이브러리와 조건
  불일치는 기존 장착 캐릭터 경로를 유지한다. 특수 Hard 도전은 캐릭터 없이 시작하고,
  대상 ID를 시작 snapshot에 고정한다. 기존 결과 저장은 성공한 수동 플레이에서
  해당 난이도 이하를 누적 해금하며 Retry·저장 재시도·Auto Play 정책은 유지한다.
  라이브러리는 작성 데이터만 소유하며 런타임에 자산을 수정하거나 폴더를 검색하지 않는다.
  공통 선택·실행·저장 코드는 Gameplay에 유지하고 ChartMaker에는 의존을 추가하지 않는다.

### ChartMaker

- `ChartHolder` 기반 편집 상태, 배치/선택 UI와 Undo/Redo
- Effect 파라미터를 포함한 `.rd` 저장, backup/복구, 최근 파일
- 설정 panel과 제작자용 validation 안내
- Preview용 Transform/Animator/Audio 표시와 명시적인 테스트 상태

## 6. Runtime Session

파일과 편집 모델은 재생 준비 경계에서 검증된 불변 Runtime package로 변환한다.
실행 중에는 파일이나 JSON을 다시 읽지 않는다. Effect 실행부는 최소한 다음만 받는다.

- 불변 Snapshot과 `PreparedEffectPlan`
- music/difficulty 같은 검증된 식별자
- 공용 chart time
- 카메라, 현재 상태, 규칙, 전환을 위한 제한된 session capability

준비와 live 세션 게시를 분리한다. 준비가 완전히 성공하기 전에는 기존 세션의 카메라,
규칙, 판정 상태를 바꾸지 않는다. Resume은 같은 세션을 유지하고, Play/Restart는
준비·commit이 성공한 뒤 새 세대를 게시한다.

Game의 현재 시작 경계에서는 `AppRoot`가 다음 플레이의 곡·난이도와 장착 캐릭터의
정의 버전·raw stat·게이지 규칙 입력을 보관한다. Game 씬의 `GameFlowController`가 준비된 채보 ID와
입력을 확인하고 규칙 자산을 세션 전용으로 복사한 뒤, 재생 시작 시 불변
`GameAttemptStartSnapshot`을 확정한다. 실패한 시작은 규칙 변경을 되돌리고,
Pause/Resume은 같은 시도를 유지하며 성공한 Retry만 새 시도를 만든다. 종료
결과는 그 시작 snapshot을 Result에 전달한다. 자동 판정을 시도 중 한 번이라도
사용하면 이후 꺼도 해당 결과는 로컬 기록·진행에 반영하지 않는다. Easy·Normal
게이지는 체력 0으로 시작하거나 플레이 중 0을 유지해도 실패하지 않으며, 채보를
끝까지 완료하고 체력이 70 이상이면 클리어한다. Hard와 특수 Hard는 체력 0에서
즉시 실패하고 이후 판정으로 부활하지 않는다. 체력이 0보다 큰 채로 끝까지
완료하면 클리어하며 0.1처럼 소수 체력도 인정한다. 현재 `clearHealth` 자산 값은
이 게이지별 종료 판정에 사용하지 않는다.
이 경계는 Game 소유이며 ChartMaker에 캐릭터/사용자 저장 의존을 추가하지 않는다.
향후 장착·조건부 능력·정산을 연결하기 전에 `GameFlowController`의 시작 조건과
시도 진행 책임을 Game 전용 소유자로 분리할지 검토한다.

## 7. Time / Judgement

모든 실행 의미는 프레임 수가 아니라 공용 chart time을 기준으로 한다. 예약 시각과
늦은 프레임의 현재 처리 시각을 별도로 보존한다. 한 프레임에서 여러 경계를 지나면:

1. 다음 Effect·입력·자동 판정 경계 중 가장 이른 시각을 선택한다.
2. 같은 시각이면 Effect의 명시 order, 입력의 sequence, 자동 판정/Miss 순으로 처리한다. 입력 처리 안에서 해당 시각까지의 유효한 롱노트 틱을 먼저 확정한다.
3. 현재 프레임 시각까지 위 병합을 반복한다. 미래 Effect를 과거 입력보다 먼저 적용하지 않는다.
4. 활성 Effect와 곡 기믹을 현재 프레임 시각으로 한 번 갱신한다.

시각 T의 규칙 변경은 T 이전 입력에 소급하지 않는다. 같은 시각에는 Effect가 먼저이며,
정확한 Miss 마감 시각에서는 기존 판정 계약대로 입력을 먼저 처리한다. 프레임 시간 역행과
같은 시각의 중복 Effect 갱신은 막는다. 같은 시각에 여러 자동 Miss가 생겨도
종료 실패가 확정되면 해당 자동 처리 묶음의 뒤 판정과 규칙 적용을 멈춘다.
다음 프레임에 늦게 도착한 입력의 허용/폐기 경계와
보정 부호는 [RhythmSystem.md](RhythmSystem.md)를 따른다.

노트 배치의 Y/시간/scroll 계산은 Snapshot의 Timing/Scroll 결과를 공유한다. X 위치,
prefab, Animator와 물리 입력은 앱별 표현이다. `PlayableJudgementSession`은
Snapshot 지점·구간과 `LongNoteTickRule`의 틱을 공용 시간축에서 처리한다. Game의 `NoteJudgementSystem`은
입력 시각, 노트별 시간 창, `GameRule` 점수와 Effect 순서를 연결한다. Preview의
자동 표시는 Snapshot target을 사용하며, `ManualTestPlayScene`은 Game과 같은 공용 판정 세션을 쓴다.

## 8. Effect / MusicGimmick

난이도별 `.rd`의 `eventDictionary`는 Effect 위치·order·stable ID·종류·명령과
수치 파라미터를 가진다. 복잡한 조건과 상태 전이는 C#만 소유한다.

`EffectRunner`는 공용 Effect와 `CallMusicGimmickEffect`를 한 목록에서 처리한다.
한 세션의 명령은 같은 MusicGimmick 인스턴스를 공유하며, 명령 호출 종료와 곡 기믹
상태 종료를 구분한다. 실패한 부작용 명령은 자동 재실행하지 않는다.

카메라 움직임의 envelope와 합성은 Shared에서 절대 chart time으로 계산한다.
ChartMaker와 Game은 계산 결과를 각자의 Transform 계층에만 적용한다. 곡 전환은
Effect 안에서 Scene을 즉시 바꾸지 않고 요청만 제출하며 앱의 프레임 완료 경계에서
처리한다.

### 연속 도전과 히든곡 분기 — 목표 계약

한 곡의 재생 세션과 여러 곡에 걸친 도전은 수명이 다르다. Game 전용 도전 진행자가
시작 시 선택한 캐릭터·스킬·제약·콘텐츠/규칙 버전을 확정하고, 곡별 세션의 성과와
분기 이력을 도전 전체에 모은다. 곡별 Effect/MusicGimmick은 검증된 대상 ID로
**전환 의도**만 제출한다. 도전 진행자는 대상 콘텐츠 확인, 다음 음원·패키지 준비,
기존 세션 정리, 새 세션 시작, 최종 결과와 해금 저장을 소유한다. Shared는 두 제품이
같이 해석해야 하는 분기 조건·시각·데이터 의미만 소유한다. ChartMaker Preview에는
Game의 영구 진행이나 실제 해금 권한을 주지 않는다.

분기 전환은 A곡의 일반 완주·실패·중단 결과로 확정하지 않는다. 곡별 세션 종료 사유와
도전 전체 종료 사유를 별도로 기록하고, B곡을 시작할 때 판정·점수·기믹 세션을 새로
만든다. 게이지·스킬을 이월할지는 제품 정책으로 결정한다. 재요청·취소·준비 실패에도
한 번의 분기만 확정하고, 실패한 준비가 해금이나 일반 최고 기록을 만들지 않게 한다.
해금은 도전 전체의 확정된 성공 조건을 Game의 사용자 진행 저장소에 적용한다.

전환 지점 T와 같은 시각의 노트를 조건에 포함할지 명시해야 한다. 현재 시간 계약은
**Effect → 입력 → 자동 판정**이므로 T에서 실행하는 Effect는 T의 입력 판정을 아직
보지 못한다. 마지막 대상 판정 뒤에 조건을 평가하도록 채보 시각을 정하거나 별도의
평가 단계를 설계해야 한다. 이 정책을 정하기 전에는 T의 판정을 포함한다고 가정하지
않는다. 끊김을 줄이려면 전환 전에 대상 음원·채보·연출 자산을 준비하고, 새 곡 시작을
가리는 연출 구간을 확보한다. 정확히 이어지는 음악은 별도의 오디오 예약 시각 계약이
필요하다.

### 선택형 제약 — 목표 계약

도전 시작 전에 제약의 안정적인 ID·버전·단계·점수·충돌 관계를 검증하고 선택 집합을
확정한다. 도전 도중 UI 선택 순서에 따라 효과가 달라지지 않도록 합성 순서를 계약으로
고정한다. 체력·판정·실패·클리어처럼 GameRule에 해당하는 효과는 규칙 수정자로,
캐릭터/스킬 제한은 시작 검증과 스킬 경계로, 시야/노트 표시는 Presentation 경계로
보낸다. 일시적인 곡 Effect 수정자와 도전 전체 제약 수정자의 소유자·적용 순서·해제
시점도 명시한다. 같은 의미의 판정 규칙이 ChartMaker Test Play에 필요하면 Shared
계약을 먼저 검토한다.

도전 기록에는 도전 정의/규칙 버전, 확정한 제약 ID·단계, 곡별 분기·성과, 전체 종료
사유를 남긴다. 일반 곡 최고 기록과 제약 조합별 기록의 인정 범위는 별도로 정한다.
현재 곡별 기록 파일의 형식을 그대로 확장하기 전에 새 저장 계약과 기존 데이터 이전을
설계한다.

### 구현 전 제품 정책

| 항목 | 정할 내용 |
| --- | --- |
| 곡 사이 상태 | 게이지·스킬·캐릭터 상태의 초기화 또는 이월 |
| 기록과 보상 | A곡 중간 기록, B곡 일반 기록, Auto Play 인정 여부 |
| 해금과 재시도 | B곡 도달/완주/클리어 중 성공 기준, 재시도 시작 지점 |
| 시간 경계 | 분기 시각과 같은 시각의 마지막 판정 포함 여부 |
| 제약 합성 | 수정자 순서, 중복 단계 충돌, 회복 금지와 회복 능력의 우선순위 |
| 콘텐츠 노출 | 목록 표시 조건과 설치 파일/메타데이터 노출 범위 |

첫 구현 단위는 A곡 조건 달성 → B곡 준비·전환 → B곡 성공 → 해금 저장의 한 경로와
체력·판정 제약의 작은 조합으로 잡는다. 분기 실패·중단·재시도·동일 시각 판정과
저장 복구까지 검증한 뒤 콘텐츠를 늘린다. 첫 출시 포함 여부는 제품 정책 결정이다.

## 9. Ownership / Lifetime

- Effect, MusicGimmick, cancellation, camera offset, rule handle, transition request는
  한 재생 세션이 소유한다.
- Effect 종료는 자신이 만든 handle만 해제한다. 겹친 다른 Effect의 출력을 초기화하지
  않는다.
- 이전 세대의 지연 callback이나 Dispose가 새 세대의 presenter를 변경할 수 없어야 한다.
- 실행·취소·예외·컴포넌트 비활성화 모두 같은 멱등 cleanup 경로를 사용한다.
  실행 중 Effect 또는 판정 컴포넌트가 독립적으로 비활성화되면 실패를 한 번만
  보고하고 시도를 무효화한다. 정상적인 씬 종료·정리 과정은 새 실패를 만들지 않는다.
- mutable runtime state를 static singleton이나 설정 asset에 저장하지 않는다.
- Preview capability는 영구 진행이나 실제 Scene/Audio 교체 권한을 갖지 않는다.

## 10. Dependency Rules

목표 의존 방향은 `Game → Shared ← ChartMaker`다. Shared는 Unity 비의존 순수 C#을
우선하며 두 앱의 구체 타입을 참조하지 않는다. Game과 ChartMaker 사이의 직접 타입
참조는 허용된 최종 구조가 아니라 제거 조건이 적힌 migration adapter로만 둔다.

`REmind.ChartCore`, `REmind.NoteRules`는 Unity 비의존 assembly이고,
`REmind.Gameplay`와 `REmind.ChartMaker`는 별도 제품 assembly다. Game/ChartMaker
Windows 빌드의 상대 제품 DLL 제외 검증 이력은 [TASKS.md](TASKS.md)에 둔다. `Play`와 `Chart`
Build Profile은 제품별 씬과 define을 소유한다. 플랫폼별 추가 설정과 수동 실행
검증은 `MIGRATION.md`와 `TASKS.md`에서 관리한다.

ChartMaker의 수동 판정 씬은 `Chart` Build Profile에 속한다. Single 씬 전환 동안
한 왕복의 전환 객체가 편집 데이터 복사본과 AudioClip을 소유한다. 편집 씬 객체를
보관하지 않고 복귀 시 뷰와 선택을 재구축한다. 각 실행은 독립 DSP 시계와
`PlayableJudgementSession`을 갖는다. `PlayableChartView`는 Game과 수동 씬의 노트
필드와 경로 표시를 생성하고, 공용 `NoteJudgeWindowProfile` 에셋은 기본 판정 창을 제공한다.
