---
owner: claude        # claude | codex | gemini | human
status: review       # todo | in-progress | blocked | review | done
branch: agent/claude-test-env-unify
updated: 2026-12-09
---

# EditMode 테스트 실패 정리 (테스트 환경 통일)

남은 EditMode 실패 5건 중 의도된 빈 채보 실패를 뺀 4건을 정리한다. 순서 의존 3건은 공통 SetUp/TearDown으로 환경을 통일하고, 노트 끌기 1건은 원인을 찾는다.

## Done

- 기준 실행(수정 전): Total 567 / Passed 562 / Failed 5
  - `EffectBaselineTests.Acceptance("GameScene_WiresFullSongAndFlow")` ("Catalog selection does not match a playable chart.", 의도된 빈 채보 실패로 판단, 손대지 않음)
  - `GameRuleSessionConfigTests.CompletedRetryReplacesOldCopyAndRetainsPreparedValues`
  - `HomeMenuActionsTests.StoryClickAndSubmit_ShowPendingNoticeAndKeepKeyboardNavigation` ("Editor is already in PlayMode")
  - `MusicSelectScrollTests.MusicSelectWrapsInBothDirectionsAndFillsItsViewport` (NRE)
  - `ColliderNotePickingTests.DragStartUsesThePressedColliderThroughTheInputCamera` (노트 끌기)
- 순서 의존 원인: `GameNoticePopupTests`가 `enteredPlayMode = true`를 `EnterPlayMode` 전에 세팅한다. EnterPlayMode의 도메인 리로드에서 private 필드가 사라져 TearDown이 Play Mode를 안 끈다. 이후 Gameplay 픽스처가 Play Mode에서 돈다. `GameRule.DestroySessionCopy`(GameRule.cs:98)가 Play Mode에서는 지연 `Destroy`라 `previous == null`이 깨지고, HomeMenu는 EnterPlayMode가 예외. HomeMenu/MusicSelect도 같은 플래그 패턴.
- 수정: 공통 베이스 `Assets/Tests/EditMode/Gameplay/EditModeIsolatedFixture.cs` 추가 (UnitySetUp/UnityTearDown에서 `Application.isPlaying`이면 ExitPlayMode). `GameNoticePopupTests`, `HomeMenuActionsTests`, `MusicSelectScrollTests`, `GameRuleSessionConfigTests`가 상속. 각 픽스처의 `enteredPlayMode` 필드와 개별 TearDown 제거, EnterPlayMode는 무조건 진입. assertion은 그대로.
- 노트 끌기 원인: 테스트 버그로 판단. 커밋 d51cbef에서 `ChartAction`이 입력 영역(placementMin/Max)을 `Awake`에서 캐시하도록 바뀜. Edit Mode에서는 Awake가 안 불려 테스트가 `chartCollider`만 리플렉션으로 넣고 영역은 0으로 남아 `TryUpdatePosition`이 false. 제품은 Play Mode에서 Awake가 돌므로 정상. 수정: `ColliderNotePickingTests.cs`에서 `Set(action, "chartCollider", region)` 대신 `Invoke(action, "Awake")`.
- 수정 후 실행: Total 567 / Passed 565 / Failed 2
  - `GameScene_WiresFullSongAndFlow` (의도된 실패)
  - `MusicSelectScrollTests.MusicSelectWrapsInBothDirectionsAndFillsItsViewport`: 깨끗한 Play Mode에서도 `MusicSelect` 씬 로드 후 `FindFirstObjectByType<MusicSelectController>()`가 null (MusicSelectScrollTests.cs:30 NRE). 순서 의존과 별개 원인.

- MusicSelectScroll 원인 2개 (둘 다 테스트 쪽):
  1. 테스트 본문 안에서 `EnterPlayMode`를 하면 도메인 리로드로 `Press()` 지역 함수가 잡은 지역 변수의 클로저 객체가 사라져 `controller` 대입에서 NRE. `[UnitySetUp]`에서 Play Mode에 들어가도록 옮김 (GameNoticePopupTests와 같은 방식).
  2. EditMode 테스트는 `yield return LoadSceneAsync`를 기다려 주지 않아 2프레임 뒤에는 씬이 아직 없음. 컨트롤러가 나타날 때까지 최대 30초 기다리도록 바꿈.
- 최종 실행 2026-12-09: Total 567 / Passed 566 / Failed 1 (`GameScene_WiresFullSongAndFlow`, 의도된 실패)

## Next

- ChartMaker 테스트(ColliderNotePicking 등)도 같은 플래그 패턴. 지금은 통과하지만 같은 베이스로 통일할지 마스터 결정.
- 생성된 `EditModeIsolatedFixture.cs.meta`가 커밋에 포함되는지 확인.

## Blockers

- 없음. 노트 끌기를 테스트 버그로 본 판단은 마스터 확인 필요.
