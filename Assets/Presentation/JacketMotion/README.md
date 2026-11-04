# Song Jacket Motion

Reusable P0 presentation module for Unity **6000.3.15f1 / URP 17.3.0**. The runtime
assembly `REmind.JacketMotion` references Unity only. It does not depend on Game,
ChartMaker, ChartCore, uGUI, or the existing CometOrbitDemo.

## 편집 위치와 재적용

### Scene에서 트랙 배치

Hierarchy에서 `SongJacketMotion → OrbitRoot → Orbit A/B/C`의 **트랙 부모**를 선택하고
Unity의 Move/Rotate/Scale 도구로 배치합니다. 트랙 Transform이 배치 기준이며
ApplyPreset·Restart·SetTime이 이를 초기화하지 않습니다. 세 트랙을 함께 옮기려면
`OrbitRoot`를 편집합니다. 부모가 다른 트랙은 Director의 `Rig → Tracks` 배열에 명시적으로 연결합니다.

Scene의 **Gizmos**를 켜면 선택한 트랙의 실제 경로와 `Start` 지점을 표시합니다.
`SongJacketMotion`을 선택하면 연결된 모든 트랙의 경로를 표시합니다. 이 표시는 EditMode에서
트랙 부모의 위치·회전·크기를 즉시 반영하며 오브젝트나 Runtime 상태를 변경하지 않습니다.
개별 트랙 선택 표시는 같은 Hierarchy 위의 Director에 연결된 트랙을 대상으로 합니다.

`Comet Head` 자식은 재생 중 애니메이션이 위치·크기를 지정하므로 배치 편집은 트랙 부모에서
합니다. 경로 형태·트랙 로컬 회전/중심·타이밍은 기존 Preset 설정을 그대로 사용하며,
트랙 Transform은 그 전체 경로를 Scene에 배치하는 변환입니다. Play 중 편집한 Transform은
Unity의 일반 동작대로 Play 종료 시 복원되므로 영구 배치는 Play 전에 저장합니다.

**애니메이션은 Animator Clip이 아니라 Preset 데이터와 Runtime 수학으로 편집합니다.**
씬의 `SongJacketMotion → JacketMotionDirector → Preset`을 클릭하면 해당 에셋이 열립니다.
`Presets/Jacket_Storyboard_2s.asset`, `Jacket_Ambient_8s.asset`은 기존 Linear 비교용입니다.
`Presets/Jacket_Eased_Deformed.asset`은 **1초 EaseInOut 한 바퀴 + 3초 정지** 비교용입니다.
세 트랙은 **0/1/2초**에 각각 시작하고, 각 트랙은 시작 시각부터 **4초**마다 반복합니다.
한쪽이 넓고 반대쪽이 좁은 윤곽은 `Deformation Lobes=1`로 만듭니다.

| Inspector 위치 | 편집 내용 |
| --- | --- |
| Preset → Loop Duration Seconds / Repeat Delay Seconds / Motion Ease | **이동 길이 / 완료 후 대기 길이 / Linear 또는 EaseInOut**. 전체 반복은 두 길이의 합입니다. |
| Preset → Card Motion | Float Amplitude·Cycles·Phase, Tilt Euler Amplitude·Phase, Scale Pulse Amplitude. 저장한 기본 자세에 합성됩니다. |
| Preset → Orbit Tracks → 해당 트랙 | Start Delay Seconds, Radius X/Y, Plane Euler Rotation, Center/Initial Phase/Revolutions, Radial Deformation·Deformation Lobes·Deformation Phase 01. |
| 트랙 → Head/Guide/Trail Material, 또는 Prefab의 각 Renderer → Material | 요소별 `.mat` 선택. 트랙 슬롯의 null은 원래 Renderer 재질 사용입니다. `.mat`의 Color·Intensity·텍스처·Noise·Flip U를 편집합니다. |

카드 이미지는 `CardMotionRoot → JacketVisualBinder → Initial Sprite/Initial Texture`에서
지정하고, 카드 재질은 `Jacket Image/Square Backing` Renderer의 `.mat`을 편집합니다.
카드의 원본 Tint/Intensity도 유지됩니다. 배경색은 원본 재질 Tint × Binder Background Color입니다.

Play 중 에셋을 편집한 뒤 Director 메뉴의 **Reapply Jacket Motion Preset** 또는
`ApplyPreset(preset)`을 호출해야 새 설정·재질 값이 반영됩니다. 재적용은 시간 0부터 시작합니다.
원본 `.mat`을 다시 복사한 뒤 Preset tint/intensity와 Focus를 곱하므로 반복 강조로 값이
누적되지 않습니다. 재질의 Flip U는 강제로 덮지 않습니다. Inspector의 `(Jacket runtime)`
인스턴스 직접 수정은 영구 저장되지 않으며 재적용 때 원본 값으로 돌아갑니다.
꼬리 `.mat`의 **Width Falloff Power / Edge Softness / Length Falloff Power**로 폭·가장자리·
길이 페이드를, **Soft Width Variation / Center Sway / Flow Noise**로 미세한 모양·밀도
변화를 조절합니다. 값 0인 변화 항목은 기본 꼬리 모양을 유지합니다.

`Radial Deformation=0`은 기존 타원이고, 음수/양수 값으로 윤곽이 달라집니다. 런타임 범위는
**-0.85…0.85**, Lobes는 **0이면 2**, 유효 범위 **1…16**입니다. 변형된 경로의 분석적 접선을
Guide·Head·Tail이 공유합니다. Guide 샘플 간격은 Ease나 대기와 무관하게 균등합니다.

EaseInOut는 smoothstep으로 이동 시작/끝 속도가 0입니다. 대기 중 카드와 Head는 제자리에
있고 Tail은 실제 경과시간만큼 줄어듭니다. **Pause는 대기 시간과 Tail/Noise까지 고정**합니다.
SetTime은 대기 구간과 음수 과거 Tail 샘플도 같은 시간 규칙으로 재구축합니다.

`Start Delay Seconds`는 트랙별 최초 시작 지연이며 기본값은 **0초**입니다. 양수이면 최초
시작 전 Head와 과거 Tail 샘플은 Initial Phase에 고정되고 Tail은 숨겨지며 Shader 시간은 0입니다.
시작 뒤에는 지연을 뺀 시간으로 이동·대기를 반복합니다. 지연 0은 기존 음수 과거 샘플의
주기적 pre-roll을 유지합니다. 카드 뒤에서 시작하는 배치는 Preset의 Initial Phase·경로 깊이와
카드의 깊이 가림으로 결정하며, 시작 지연만으로 Head를 숨기지는 않습니다.
Guide는 지연과 무관한 고정 경로입니다. 모든 초 단위 값은 Director 재생 시계 기준이므로
Playback Speed와 Focus 속도 배율을 변경하면 실제 경과시간은 달라집니다.

## Use

1. Open `Demo/JacketMotionDemo.unity` and enter Play Mode, or put
   `Prefabs/SongJacketMotion.prefab` in a scene with a URP camera.
2. Assign the camera to Director → Rig → View Camera. Keep the rig outside a Canvas,
   use uniform rig scale, and keep CardMotionRoot and OrbitRoot separate. Card tilt
   must not parent or deform the orbit root. No additional Animator should write the
   card motion root.
3. Assign Binder → Initial Sprite or Initial Texture, or call the corresponding API.
   Sprite takes precedence if both initial fields are set.
4. Choose `Presets/Jacket_Storyboard_2s.asset` (three tracks) or
   `Presets/Jacket_Ambient_8s.asset` (two tracks). Tune asset fields and call
   `ApplyPreset` or the Director's **Reapply Jacket Motion Preset** context command.
   Applying intentionally resets phase to zero while preserving playing/paused state.

The demo buttons and Space/R/J/P/F control pause, restart, texture, preset, and focus.
Its slider pauses and scrubs the entire ribbon, not only the head. The IMGUI demo
allocates UI text/layout separately from the allocation-free runtime motion update.

```csharp
director.ApplyPreset(profile);
director.SetJacket(sprite);          // Native Sprite mesh, including packed atlas UVs.
director.SetJacketTexture(texture);  // Distinct Texture API; null clears the image.
director.Play();
```

No existing MusicSelect/Result scene is automatically connected or modified. UI
integration is a later adapter task. The generation tool is intentionally restricted
to an isolated project; normal use opens the delivered assets rather than rebuilding
over the user's working scene.

## Ownership and time

| API | Defined behavior |
| --- | --- |
| Play / Pause / Resume | Play evaluates the current time. Pause freezes time, mesh and shader noise. Resume continues from it. |
| Stop / Restart | Stop resets time, restores the captured card base pose and hides guides/heads/tails. The static jacket stays visible while enabled. Restart plays from zero. |
| SetTime | Finite values clamp to zero or greater; playback state is unchanged. Rebuilds head, card and full ribbon from the requested absolute time, including while stopped. |
| ApplyPreset / SetJacket | Snapshot the preset and reset phase on preset changes; image swaps keep phase. Discard old ribbon geometry and rebuild from current settings/time. Null image hides the whole effect. Null preset safely stops it. |

OnDisable stops/clears; OnEnable reapplies the inspector preset and starts at zero if
Play On Enable is checked. Base pose is captured once per assigned card transform,
not from the previously animated pose. Stop/Focus/Restart cannot multiply scale or
accumulate tilt. `Advance(double)` exposes the same clock step used by Update for
deterministic tests and explicit single steps **only while Playing**. Calling it
alongside active Update advances time twice. External absolute-time control uses
Pause + SetTime; Advance does nothing while Paused or Stopped.

Focus is an immediate P0 scale/intensity/speed switch. Speed affects the **increment**
of the elapsed clock, not elapsedTime multiplied by a new rate. Changing focus thus
keeps orbit phase continuous. Focus scale/intensity change immediately; smoothed
focus weights remain P1. SetFocused while stopped stores the flag for next playback.

## Geometry and rendering

- Ellipse position and signed analytical geometric tangent use integer revolutions per loop.
  Negative revolutions reverse direction; zero holds the head stationary and hides
  the trail. Direction is the path tangent, even while motion is waiting; timing's
  PhaseSpeedPerSecond is zero during the wait. Integer card cycles stay periodic.
  `JacketMotionTiming` maps active+delay time to Linear or smoothstep motion phase.
  Radial deformation is `r=1+a*cos(lobes*theta+phase)`, with an analytical derivative.
- A fixed guide LineRenderer is updated only during configuration. The ribbon samples
  `time - trailTime ... time` with cached vertex/UV/color/index arrays. Head is separate.
- A procedural ribbon was chosen over TrailRenderer because engine-time trail aging
  would shorten a paused tail and history cannot reproduce arbitrary scrubs. A full
  periodic pre-roll is rendered at time zero for tracks with zero start delay. Positive
  start delay holds all earlier samples at the initial phase and hides the tail before
  the first start. Loop wraps never clear history; there is
  no previous-frame segment to bridge after a scrub, teleport or image/preset swap.
- The square backing and fitted image are separate opaque depth-writing meshes. A
  rectangular texture fits inside the square without stretching. Sprite vertices,
  triangles and UVs preserve original pivot-centered aspect, trimming, tight packing,
  rotated packing and atlas subrects without requiring readable texture pixels.
  The current card shader ignores texture alpha and writes opaque depth. Alpha-zero
  pixels **inside** the image mesh display their stored RGB; use opaque jacket art.
  Tight-mesh areas outside the Sprite triangles show the backing. Transparent-image
  compositing against the backing is not currently provided.
- Root scale should remain uniform; perspective/intentional tilt foreshortens the
  square naturally. Material/mesh references are explicit and restored on destruction.
- Card shader contract: `_BaseMap`, `_Color`, `_Intensity`, `_UVRect` (identity because
  the mesh supplies actual UVs). Head/guide/tail: `_Color`, `_Intensity`. Tail adds
  `_FlipU=0`, `_MotionTime`, `_LoopDuration`. U=0 is head, U=1 is tail; V is width.
  `_LoopDuration` is the complete active+wait period and `_MotionTime` is time inside
  that period after subtracting the track start delay, or zero before its first start.
  Shader noise freezes with the director clock. Original material tint
  and intensity multiply runtime settings; `_FlipU` retains its authored value.
- No render texture, camera singleton, global Volume edit, or gameplay clock is used.
  Demo Bloom is a dedicated profile; camera/depth/Bloom evidence is recorded below.

## Data and resource limits

Preset assets are read into runtime value snapshots. Editing the source asset does
not change an active snapshot until ApplyPreset. Referenced material assets are also
resampled only on configuration using CopyPropertiesFromMaterial, not each frame.
Null track overrides return to clones of the original renderer material; destruction
restores its original reference. Track objects are reused when the
count decreases; extra tracks are instantiated only on configuration and reused
later. Director destroys only its own extra objects; presenters/binder own their
private materials/meshes. Shared asset materials and source meshes are restored.

Safe limits: up to 32 tracks, 16–512 guide samples, 8–256 ribbon samples, signed cycle
counts -32…32, active duration 0.01–86400 seconds, wait and track start delay 0–86400 seconds. Invalid loop/speed/focus values use finite
clamped runtime values; invalid orbit geometry disables that track. Trail duration
is limited to 95% of the active duration. NaN/Infinity times are ignored by the Director and
return neutral/base poses from the evaluators. Missing references fail closed rather
than searching the scene. Optional camera omission uses local +Z view direction.

The normal motion Update contains no new arrays/materials, LINQ, string creation,
Instantiate or Destroy. Image/preset/configuration calls intentionally allocate their
new geometry/snapshot buffers; these are commands, not per-frame operations.

## Files and completion

- Runtime: Preset/settings, EllipseOrbitEvaluator, CardMotionEvaluator, rig/pose/state
  contracts, snapshot/material ownership, Binder, Presenter, Director.
- Rendering: Card, Head, Trail shaders and four authored materials.
- Prefabs: reusable rig and track template. Presets: 2s/8s. Demo: camera, dedicated
  Bloom, controls and installation scene. Tests: independent EditMode fixtures.

### P0

- [x] Independent module, explicit references and square Sprite/Texture binder.
- [x] Absolute orbit/card evaluators, snapshot preset, signed integer cycles.
- [x] Independent guides/heads/ribbons, lifecycle/state/Focus/scrub APIs.
- [x] Opaque card depth and URP emission shader implementation.
- [x] Editable rig/demo, 2s/8s presets and automated tests supplied.
- [x] Runtime tests, GPU/occlusion/Bloom and scoped 600-second observation recorded below.

### P1 / P2

- [ ] P1 crystals, sparkle/stardust, dual core/halo ribbons and smooth focus weights.
- [ ] P2 actual song/result integration, additional themes, audio-reactive behavior,
  Timeline/VFX Graph and large particle systems.

## Verification

### Scene 배치 편집 검증

- Runtime·Editor·테스트 어셈블리의 Roslyn 컴파일 통과.
  [격리 Unity EditMode 결과](../../../Logs/JacketMotion/Placement/editmode-01.xml)는
  **36/36 통과**, 실패/skip 0이다. 추가 회귀는 이동·회전·비균등 크기를 적용한 트랙 부모가
  ApplyPreset·Restart·SetTime 뒤 유지되고 Head·Guide·Tail 좌표가 같은 배치를 따르는지 검사한다.
- [최종 배치 GPU 검사](../../../Logs/JacketMotion/Placement/capture-02.log)는 **4,089개 검사**를
  통과했다. 배치된 트랙 3개의 이동·회전·균등 크기, 격리 Probe 씬의 저장/재로드,
  재적용·Restart, Head·Guide·Tail의 변환 일치를 확인했다. GPU 외형 검증은 균등 크기 기준이다.
  범위와 캡처는 [배치 검증 기록](../../../Logs/JacketMotion/Placement/README.md)에 있다.

선택 Gizmo는 코드 검토와 Editor 컴파일까지 확인했으며 실제 Scene-view 조작·UI 화면 검증은
수행하지 않았다. 새 PlayMode lifecycle·Player 빌드·장시간 관찰은 포함하지 않는다.
아래 35개 결과는 이 배치 편집 변경 이전 기록이다.

### 트랙 시작 지연 검증

- Runtime과 테스트 어셈블리의 Roslyn 컴파일 통과. 새 회귀 **9개 케이스**를 추가했다.
  1/2초 최초 시작 전 고정, ±1회전, 4초 반복, 지연 0의 기존 pre-roll,
  잘못된 지연 입력, 한쪽이 넓은 단일 lobe, 꼬리 과거 샘플·Shader 시간,
  snapshot 보존·Pause·Restart·SetTime을 다룬다.
  [격리 Unity EditMode 결과](../../../Logs/JacketMotion/Teardrop/editmode-01.xml)는
  기존 26개와 새 9개를 합쳐 **35/35 통과**, 실패/skip 0이다.
- [Teardrop GPU 검사](../../../Logs/JacketMotion/Teardrop/capture-01.log)는 **510개 검사**를
  통과했다. Editor 절대시간 렌더링으로 세 트랙의 카드 뒤 가림, 1초 이동·3초 대기와
  0/1/2초 시작을 확인했다. [GIF](../../../Logs/JacketMotion/Teardrop/teardrop-stagger.gif)는
  96프레임이다. 새 PlayMode lifecycle·Player 빌드·장시간 관찰 결과는 아니다.
- [검증 요약](../../../Logs/JacketMotion/Teardrop/verification-summary.json)에서 실행 소스의
  격리본 일치와 보호 파일 **132/132 변경 없음**을 확인했다. 이 README의 검증 결과 갱신은
  테스트 스냅샷 이후 문서 변경이며 실행 코드에는 영향을 주지 않는다.

### 후속 Ease/대기/변형/재질 검증

- [자동 테스트](../../../Logs/JacketMotion/Extension/editmode-01.xml): **26/26 통과**,
  실패/skip 0. 기존 15개와 새 11개를 함께 실행했다. Linear/대기 0 호환, 시작/끝 속도,
  2초+1초 경계, 역회전·변형 접선, Guide/Head 일치, 꼬리 수축, snapshot/상태와 재질
  override·원본 보존·재적용·null 복귀를 확인했다.
- [Editor GPU 검사](../../../Logs/JacketMotion/Extension/capture-02.log): **25개 통과**,
  100초 모의시간, 측정된 steady evaluator allocation **0 bytes**, 36프레임 생성.
  카드/head 대기, 반복 연결, Stop/Restart, 재질 값, 40회 프리셋 변경 시 자원 수 유지와
  명시적으로 호출한 cleanup 코드 경로를 검사했다.
- [비교 GIF](../../../Logs/JacketMotion/Extension/eased-deformed.gif)는 Editor에서
  절대시간을 렌더링한 결과다. 새 PlayMode·실입력·Player 실행 또는 600초 관찰은 아니다.
  최초 capture의 EditMode OnDestroy 미호출 문제는 후속 하네스가 callback 본문을
  명시적으로 호출하도록 수정했다. 실제 PlayMode lifecycle 증거는 아래 이전 P0 검사다.
- 꼬리 상세 설정 on/off는 **22,844픽셀** 차이를 확인했다.
  [독립 검토](../../../Logs/JacketMotion/Extension/ReviewStatus.md)에 범위·중간 실패·
  최종 소스 일치 여부를 기록했다. 기존 Linear 2초/8초 프리셋, Game/Maker·기존 씬은
  변경하지 않았다.

### 이전 P0 기준선

아래 결과는 이번 후속 Runtime 변경 전의 P0 검증 기록이며 새 600초 실행을 뜻하지 않는다.

Runtime Roslyn compilation passed with no warnings. Unity execution was performed
by the rendering/integration owner in the isolated project, not the user's original
Unity session. Evidence is in [Logs/JacketMotion](../../../Logs/JacketMotion).

- Final [EditMode result](../../../Logs/JacketMotion/editmode-03.xml): **15/15 passed**,
  zero failures/skips. Orbit/card determinism and invalid inputs, binder aspect/UVs,
  state/base-pose behavior, snapshot isolation, track reuse and ribbon reconstruction.
- [Initial GPU/soak log](../../../Logs/JacketMotion/capture-01.log): **53 checks**,
  2s/8s loop closure, state/image/preset changes, real front/back depth occlusion and
  complete resource destruction. Card stops a head behind it, while a front head
  remains visible. These are actual GPU/editor PlayMode checks.
- [Soak summary](../../../Logs/JacketMotion/soak-summary.json): **600.0000285 real
  seconds**, 1,493,625 motion evaluations, measured module allocation **0 bytes / max
  0**, stable **14 owned materials / 5 owned meshes** after count-change reuse.
  Destruction returned owned resources to zero. This is module allocation, not all
  Editor/IMGUI allocations or a standalone Player benchmark.
- The soak used the initial captured Runtime. The later one-line registration of
  supplied tracks before a null/invalid preset was checked with final short tests;
  it did not receive another 600-second run. Source manifests distinguish snapshots.
- The first generated Bloom profile lacked a persistent component subasset. It was
  repaired and reloaded, with threshold **1.05**, intensity **0.45**, scatter **0.65**;
  [repair log](../../../Logs/JacketMotion/bloom-repair.log). The initial soak images
  therefore do **not** prove the demo-specific Bloom.
- [Post-capture GPU log](../../../Logs/JacketMotion/post-capture-01.log) verifies
  repaired Bloom, a 4:3 camera view and shader vertex RGB/alpha, texture alpha and
  FlipU. Bloom-only on/off differs in **188,719 pixels**, maximum **15/255** per
  channel. [Bloom on](../../../Logs/JacketMotion/jacket-bloom-only-on.png) /
  [off](../../../Logs/JacketMotion/jacket-bloom-only-off.png).
- The first two unit runs were 14/15 due to an EditMode fixture's lifecycle dispatch
  assumption and then SendMessage restriction. The fixture now calls that callback
  body explicitly; actual enable/disable dispatch was also checked in PlayMode.
  See [independent findings](../../../Logs/JacketMotion/ReviewFindings.md).

No Player build, complete Game/ChartMaker regression build, physical input or user
visual approval was performed. Existing scenes, render settings, player saves and
art remain unchanged. The module demo uses existing opaque jacket art through
references, and owns its own Bloom profile; P1/P2 remain unchecked above.
