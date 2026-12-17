---
owner: claude
status: review
branch: main
updated: 2026-12-17
---

# 추가 노트 그룹

원래 채보에 없는 노트(빨간 노트, 어노말리 중 롱노트 등)를 그룹으로 담아, 곡 스크립트가 켜고 집계할 수 있게 한다.

## 마스터 결정 (2026-12-17)

- 추가 노트는 점수·만점·랭크에 넣지 않는다. 게이지에만 반영한다.
- `.rd`에서 기존 `notes`와 섞지 않고 별도 필드에 그룹(태그)별로 담는다.
- ChartMaker에서는 그룹 이름("red", "anomaly" 등)을 만들고 지우면서 고른 그룹에 노트를 찍는다.
- 곡 스크립트는 판별(갈지 말지)과 진행(실제로 하는 일)을 나눈다. 시점은 코드가 아니라 채보의 Trigger(Effect) Note가 정한다.

## 단계

1. `.rd` 필드·문서 모델·컴파일·Runtime Package (끝, 미커밋)
2. Game 판정(게이지만), 그룹 켜기·끄기, 그룹별 집계 (끝, 미커밋. 켜는 호출은 3단계에서 연결)
3. 곡 스크립트 판별·진행 분리, Trigger Note 종류, `ShowNotes`·`Notes(group)` (끝, 미커밋)
4. ChartMaker 그룹 만들기·지우기, 고른 그룹에 노트 찍기
5. 그룹별 외형(SongData 지정)

## Done

- 1단계. `.rd` 최상위 선택 필드 `extraNotes`(그룹 이름, `startsHidden`, 원래 채보와 같은 행 형식의 `notes`). 형식은 `Assets/Docs/ChartFormat.md` 18.4절.
- ChartCore: `ChartDocument.ExtraNoteGroups`(`ChartExtraNoteGroup`), `PlayableChartSnapshot.ExtraNoteGroups`(`PlayableExtraNoteGroup`: 노트·판정 타깃·구간). 원래 채보의 `Notes`와 점수 합계에는 들어가지 않는다.
- 검증: 그룹 이름(글자·숫자·`_`·`-`, 32자 이하, 고유), 노트 ID 전체 고유, 중앙 노트 금지, 같은 레인·같은 시각 시작 금지(`EXTRA_NOTE_LANE_TIME_COLLISION`).
- Runtime Package: 그룹이 있을 때만 `Version: 4`와 `ExtraGroups`. 그룹이 없으면 기존 버전 그대로.
- ChartMaker: `ChartFile.ExtraGroups`, `ChartFileCodec.Serialize(..., extraGroups:)`, `ChartHolderDocumentAdapter.AddExtraGroups`, 패키지 내보내기 연결.
- 테스트: `ExtraNoteGroupTests`(ChartCore), `ExtraNoteFileTests`(ChartMaker). 배치 모드로 새 테스트 19개와 주변 채보 형식 테스트를 합쳐 126/126 통과. EditMode 전체는 미실행.

- 2단계. 판정 세션 하나(`PlayableJudgementSession`)가 원래 노트와 추가 노트를 시간순으로 같이 다룬다. 그래서 한 번의 입력은 먼저 오는 노트 하나에만 쓰인다. 결과에는 `ExtraGroup`(원래 노트는 null)이 붙는다.
- 꺼진 그룹의 노트는 입력을 받지 않고 Miss도 나지 않으며 `PendingNoteCount`에서 빠진다(곡 끝 판단에 영향 없음). `SetExtraGroupShown(group, shown, 시각)`로 켜고 끈다. 켤 때 이미 시작 시각이 지난 노트는 결과 없이 건너뛴다. `Reset`은 그룹을 처음 상태로 되돌린다.
- Game: `NoteJudgementEvent.ExtraGroup`. `GameplaySessionState`는 추가 노트에서 게이지만 바꾸고 점수·콤보·판정 수(`JudgedNoteCount`)는 그대로 둔다. `GameFlowController`의 결과창 집계(Perfect+ 등)에서도 뺀다.
- `NoteJudgementSystem.SetExtraGroupShown(group, shown)`(뷰 표시도 같이 바꿈), `GetExtraNoteCount(group)`(`ExtraNoteTally`: 그룹별 전체·성공·놓침, 노트 단위. 롱노트는 한 번만 센다).
- `PlayableChartView.Build`가 추가 노트 뷰도 만든다. 꺼진 그룹의 뷰는 등록될 때 숨겨지고 재시작 때 다시 숨겨진다.
- 테스트: `ExtraNoteGroupTests`에 세션 테스트 5개 추가, `ExtraNoteGameplayTests` 3개. 배치 모드로 관련 152/152 통과. EditMode 전체는 미실행.

- 3단계. 공용 Effect 두 종류 추가: `song.check`(ChartMaker 표시 `Song script check`), `song.go`(`Song script go`). 파라미터는 `song.event`와 같은 `{"name":"키"}`. `IEffectSongEventService.Raise(SongScriptCall, name)`로 종류를 같이 넘긴다.
- `SongScript.Check(play, key)`·`Go(play, key)` 추가. `SongScriptGate`가 그 판의 통과한 키를 기억하고, 마지막 판별이 통과인 키만 `Go`로 보낸다(`GameFlowController.HandleSongEvent`).
- `SongPlay.Notes(group)`(`ExtraNoteCount`: Total·Hit·Missed), `ShowNotes(group)`, `HideNotes(group)`. `GameFlowController`가 `NoteJudgementSystem`에 잇는다.
- 테스트: `SongScriptGateTests` 5개, `EffectRuntimeTests`에 1개 추가. 배치 모드로 관련 107/107 통과. EditMode 전체는 미실행.
- 문서: `EffectGimmickGuide.md`(song.check·song.go), `MusicContent.md`(판별·진행, 추가 노트 그룹).

- 4단계 앞부분(보존만). `ChartExtraGroupState`가 연 파일의 그룹을 보관하고 `ChartToFile`의 직렬화 3곳(BuildText, 저장 검증, 실제 저장)이 다시 쓴다. `ChartManager.ClearChart`가 비우고, Manual Test Play 왕복(`ChartMakerEditSessionState`)에서 복원한다. 관련 테스트 64/64 통과, 전체 미실행. ChartMaker를 실제로 열어 저장해 보지는 않았다.

- 4단계 나머지(마스터 결정: A 방식. "다른 그룹은 흐리게 보이고 선택도 안 되지만 노트 배치 규칙에는 해당된다"). 4단계 앞부분의 "파일 그룹을 따로 보관" 방식은 아래로 바뀌었다.
  - 데이터: 모든 그룹의 노트를 같은 `ChartHolder` 행에 두고 `noteLayers[6]`·`airLayers[4]`(null=원래 채보)로 그룹을 표시한다(`ChartHolder.Layers.cs`). 그래서 기존 배치 규칙(같은 칸 금지, 롱노트 짝짓기)이 그룹을 가리지 않고 그대로 적용된다. `AddNote`가 편집 중인 그룹을 표시로 넣고 `CloneData`가 복사하므로 이동·붙여넣기·실행 취소가 표시를 유지한다.
  - 상태: `ChartExtraGroupState`(그룹 목록, `ActiveGroup`, `Changed`, `TryCreate`/`SetActive`/`SetStartsHidden`/`Remove`). 열 때 `Merge(file)`로 합치고(겹치면 FormatException으로 거부), 저장 때 `ChartToFile.Serialize`가 `Split`으로 나눈다. `AlignLongNotes`는 롱노트 뒤 점을 시작점 그룹으로 맞춘다.
  - 잠금: `ChartManager.TryGetNoteData`·`TryGetNotePosition`·`DeleteNote`가 편집 그룹 밖 노트를 거부한다. `ChartNoteSelectable.SetLocked`가 흐리게 하고(스프라이트 알파 0.3, 메시 색 0.35배) 클릭 선택에서 뺀다. `ChartPlacementController.RefreshLayerLocks`가 그룹 변경과 뷰 재생성 때 갱신한다. 추가 그룹 편집 중에는 원래 채보 전용 요소(센터·노브·Speed·Effect·Camera·Marker)가 잠기고 새로 찍을 수도 없다.
  - UI: Edit 메뉴 아래 Note group 항목(`ChartMakerTopMenuController.NoteGroups.cs`). 그룹 삭제는 그 그룹 노트를 지우고 실행 취소 기록을 비운다.
  - 테스트: `ExtraNoteFileTests`에 편집기 쪽 5개. 배치 모드로 `REmind.ChartMaker.Tests` 전체와 관련 172/172 통과. EditMode 전체는 미실행.

- 5단계. `SongDataAsset.extraNoteLooks`(그룹 이름 + 색, Inspector의 Song Script 아래 `Extra Note Looks`)와 `TryGetExtraNoteColor`. `PlayableChartView.Build`에 추가 노트 뷰를 꾸미는 콜백을 넣었고 `DemoPlayController.StyleExtraNote`가 `NoteTint.Apply`로 색을 입힌다. `NoteTint`는 스프라이트 색, 메시의 색 속성(MaterialPropertyBlock), 롱노트 리본(`NoteLength.SetRibbonTint`)을 밝기·알파는 두고 색조만 바꾼다. 테스트 `ExtraNoteLookTests` 3개, 관련 63/63 통과. 실제 화면 색은 미검증.

- 납치를 판별·진행으로 합침(마스터 지시 2026-12-17 "Lament Rain => Designant로 넘어가는 부분, 작성해볼까?"). `SongPlay.GoToSong(musicId, atSongEnd=false)` 추가. `song.go` Effect가 스크립트의 `Go`를 부른 뒤 앱에 전환 여부를 묻고(`SongEventEffect.AppDefinedTarget`), `GameFlowController.CanTakeOverAtChartPoint`는 그 `Go` 안에서 `GoToSong`이 불렸을 때만 허용한다. 곡 끝 전환은 `atSongEnd` 요청이 있을 때만.
- 지운 것과 이유: `SongTakeoverEffect`(`song.takeover`), `SongScript.ShouldContinueIntoNext`, `GameFlowController.takeoverPointReached`·`SongScriptContinuesIntoNext`. 같은 일을 하는 경로가 둘이 되지 않게 하려는 것이고, `song.takeover`를 쓰는 `.rd`는 없었다. 그 Effect의 테스트는 `song.go` 전환 테스트로 바꿨다.
- `LamentRain.cs`를 `Check`/`Go`(키 `to-designant`, Normal 게이지 70% 이상)로 다시 썼다. 관련 테스트 75/75 통과, 전체 미실행.
- 주의: Lament Rain 채보에 `to-designant` 판별·진행 Event Note가 아직 없다. 넣기 전에는 designant로 넘어가지 않는다(전에는 곡 끝에서 넘어갔다).

- 음원 뒤 Event Note(마스터 2026-12-17 "채보로 정하자. 한가지 걸리는거는, 기존 음악이 끝나고 이후시점이라는 점이야"). 곡 시계는 원래 `GamePlay.SetCompletionTimeMs`로 음원보다 길게 갈 수 있었고 마지막 노트+1000ms만 넣고 있었다. 이제 `PlayableChartEnd.RequiredTimeMs`(마지막 노트·추가 노트 +1000ms, Event Note +100ms)를 넣는다. 진행 이름 `키/단계`는 `키`의 판별로 열린다(`SongScriptGate.CheckKeyOf`). `LamentRain.cs`: 진행 `to-designant/anomaly`에서 자기 Presentation을 켜고, 진행 `to-designant`에서 넘어간다. 관련 테스트 93/93 통과, 전체 미실행.
- 없는 것: Lament Rain SongData의 Presentation Prefab(어노말리 화면)과 채보의 Event Note 세 개, 전환 화면(마스터에게 물음).

- 전환 방식(마스터 2026-12-17 승인): `SongTransition { Immediate, Screen }`, `GoToSong(musicId, transition, atSongEnd)`. Screen은 공용 곡 진입 창을 쓴다(마스터 2026-12-17 "일반 공용 화면전환을 쓸것같아"): `SceneTransitionController.CoverInPlace`(씬 로드 없는 덮기) + `AppRoot.TryCoverNextSong` + `DemoPlayController.BuildSongIntro`. 임시 검은 화면(OnGUI)과 초 수 칸은 지웠다. 한계: 채보 교체가 창의 In(0.45초)이 다 덮기 전에 일어난다. `LamentRain.cs`는 Immediate다(마스터 2026-12-17 "바로 이어서 넘어가는거야"). Screen을 쓰는 곡은 아직 없다. 관련 테스트 통과, 화면 미검증.

- 연출 부품(마스터 2026-12-17 "어노말리는 C로 할거야. 깨짐과 수복은 B로 해보자"). `SongAnomalyVolume`(실행 중 Volume·프로필 생성: ChromaticAberration, LensDistortion, FilmGrain, ColorAdjustments, 깜빡임), `ScreenShatter`(주 카메라를 RenderTexture로 돌리고, 멀리 둔 직교 카메라가 조각 메시를 그림. 순수 계산은 `ScreenShardLayout`), 셰이더 `Assets/Art/Rendering/ScreenShard.shader`, `SongPlay.Find<T>()`. Gameplay asmdef에 URP 런타임 참조 2개 추가. 프리팹 `Assets/Prefabs/Presentation/AnomalyVolume.prefab`·`ScreenShatter.prefab`은 일회성 에디터 스크립트(batchmode)로 만들고 스크립트는 지웠다. `lament_rain.asset`의 Presentation Prefab에 AnomalyVolume 연결. 수치 전부 임시.
- 미검증(중요): 두 연출 모두 화면으로 본 적 없다. ScreenShatter는 RenderTexture 상하 뒤집힘·색, 후처리와의 조합, HUD 캔버스 방식에 따른 결과를 확인해야 한다. ScreenShatter를 쓰는 곡은 아직 없다.

- A. `SongTransition.AfterResult`: 곡 끝 → 결과 저장 → `AppRoot.ReserveSongAfterResult` → Result 화면. `ResultMenuActions`의 Retry/Next/MusicSelect가 먼저 `TryStartSongAfterResult`(납치로 선택, 게이지 새로 시작, `TakeoverSourceMusicId` 기록)를 부른다. `DemoPlayController`는 납치 선택이면 잠긴 곡도 준비한다. `takeoverStartHealth`는 nullable이 됐다. 미검증: 실제 화면, Esc로 결과 화면을 나갈 때 경로.
- B. `ChartMakerManualTestPlay`가 `Split` + `AddExtraGroups`로 그룹을 따로 넘긴다. `ManualTestPlayScene`은 숨김 시작 그룹의 뷰를 끈다. Manual Test Play에는 점수가 없다. In-Game Test Play(`ChartTestPlay`)와 Preview는 에디터 오브젝트 연결(`ViewBindings`) 때문에 그대로 뒀다.

- C. `AppRoot.RecentSongs`(끝까지 플레이한 곡, 세션 한정, 최대 32) → `SongPlay.RecentSongs`, `PlayedJustBefore(...)`.
- D. `SongScript.NextMusicIds`(기본은 `NextMusicId` 하나), `SongScripts.NextSongsOf`, `AppRoot.CanTakeOverTo(source, difficulty, wanted)`. `GameFlowController`는 스크립트가 고른 곡(`nextSongMusicId`)으로 넘어간다. 미리 불러 두기는 첫 후보만.
- E. `SongDataAsset.anomalyGaugeRule`(Inspector `Anomaly Gauge Rule`): 다른 곡에서 넘어와 시작될 때만 쓰는 게이지. `GameFlowController.TakeoverConditions`가 능력 없음 + 게이지 시작값으로 시작하게 한다(마스터 2026-12-17 "곡전용게이지는 어노말리에만 있을거야"). 아직 값을 넣은 곡은 없다.
- A~E 미검증: 실제 플레이로 확인한 것은 없다.

## Next

- 마스터에게 물은 것: 판별·진행 지점 위치, 넘어가는 방식(즉시 / 어노말리 뒤 전환 화면).
- 5단계까지 코드는 끝났다. 전부 미커밋이며 마스터 확인과 커밋 지시를 기다린다.
- 미검증(중요): Game에서 추가 노트가 실제로 어떻게 보이고 판정되는지 플레이로 확인하지 않았다. 추가 노트가 든 채보와 곡 스크립트가 아직 없다.
- 미검증(중요): ChartMaker를 실제로 띄워 보지 않았다. 흐림 표시가 어떻게 보이는지, 메뉴 배치, 클릭·박스 선택·드래그·붙여넣기·실행 취소가 그룹과 함께 맞게 도는지 마스터 PC에서 확인이 필요하다.
- ChartMaker의 Test Play·Preview는 모든 그룹을 일반 노트로 보여 주고 판정한다(점수 포함). 숨김 그룹 처리와 점수 제외를 Test Play에도 넣을지는 미정.
- 기존 `Song takeover point`(`song.takeover` + `ShouldContinueIntoNext`)는 그대로 뒀다. 판별·진행 구조로 합치는 것(`play.GoToSong`)은 따로 할 일이다.
- 내 판단(마스터 확인 안 받음): 추가 노트 판정도 캐릭터 규칙에 판정 완료로 알린다(`NotifyJudgementCommitted`). 곡 스크립트의 `OnJudgement`는 추가 노트에서는 부르지 않는다(3단계에서 API를 다시 본다).
- 실제 `IChartTransform` 구현은 테스트용 하나뿐이다. 변환기는 문서 전체를 받으므로 추가 노트도 직접 다뤄야 한다.
- 롱노트끼리 같은 레인에서 겹치는 경우의 검증은 아직 없다.
- ChartMaker의 Manual Test Play는 아직 추가 노트를 문서에 넣지 않는다(4단계).

## Blockers

- 미검증: 실제 플레이로 확인한 것은 없다. 추가 노트가 든 채보가 아직 없고, 화면 표시(일반 노트와 같은 프리팹으로 나옴)도 눈으로 보지 않았다.
- 주의: ChartMaker 편집 화면은 아직 `extraNotes`를 들고 있지 않다. `extraNotes`가 있는 `.rd`를 ChartMaker에서 열어 저장하면 추가 노트가 빠진다(4단계에서 해결).
