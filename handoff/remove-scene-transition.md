---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# 화면 전환 연출 지우기

담당: claude · UI 파이프라인. 마스터 지시(12-15): "지금 사용되는 화면전환이랑 관련 프리팹, 애니메이션 지워줘." 그림 원본 폴더도 지우기로 했다(마스터: "어디서도 안쓰는거라고? 지워줘").

## Done

- 씬 이동: `SceneTransitionController`를 연출 없는 로더로 줄였다(217줄에서 28줄). 씬을 비동기로 불러와 준비되면 바로 바꾸고, 그동안 `IsTransitioning`만 참이다. 클래스 이름과 GUID를 그대로 둬서 `AppRoot`와 화면들의 입력 막기 코드는 바꾸지 않았다.
- `Bootstrap.unity`: `AppRoot/Animator` 아래의 `CrystalOverlayTransition`, `CrystalTransition`, `SceneFadeCover`와 옛 `Animator`·`SpriteRenderer` 컴포넌트를 뗐다. Unity batchmode의 일회성 에디터 스크립트로 저장했고 스크립트는 지웠다. 오브젝트 이름 `Animator`는 그대로다.
- 지운 것(이유: 전환 연출에만 쓰였다. GUID 참조로 확인)
  - 프리팹: `Assets/Prefabs/Transitions/` 2개
  - 애니메이션: `ReMind_CrystalTransition`, `ReMind_CrystalOverlay`(+`_Intro`, `_Loop`, `_Outro`), 옛 전환 `MusicSelected.anim`과 `AppRoot.controller`(Bootstrap의 꺼 둔 Animator만 쓰던 것)
  - 스크립트: `Presentation/Transitions/` 3개(`CrystalTransitionPlayer`, `CrystalHaloGraphic`, `CrystalOrbitGraphic`)
  - 에디터: `Assets/Editor/CrystalTransition/` 8개, `BootstrapTransitionBinder.cs`
  - 미리보기 씬: `Scenes/prev/CrystalPreview.unity`, `CrystalOverlayPreview.unity`(빌드 목록에 없음)
  - 그림 원본: `Assets/Art/Transitions/` 전부, `Assets/Art/TransitionFX/`(약 180MB)
  - 문서: `Assets/Docs/CrystalTransition.md`
- **남긴 것:** `Assets/Art/TransitionFX/GuidedWarp60/Sprites/Rays/ray_dotted.png`. `CharacterOverlay.prefab`이 쓴다. 경로와 GUID를 지키려고 폴더 뼈대만 남겼다.
- `PlayableGameSmokeRunner`: 연출 검사(흰 화면, 오버레이, 어두운 덮개, 연출 진행)만 뺐다. 로드 중 입력 막기, 두 번째 Play가 끼어들지 않기, 곡이 한 번만 시작하기 검사는 남겼다. 설정 탭 번호도 지금 순서(0 게임플레이, 1 화면, 2 오디오, 3 조작)에 맞췄다(12-14 화면 탭 추가 뒤로 어긋나 있었다).
- 문서: `ARCHITECTURE.md`, `MIGRATION.md`, `GameOverview.md`, `GameplayStructure.md`, `PRODUCT.md`의 전환 설명을 고쳤다. `TASKS.md` 282·296행의 옛 경로 언급은 과거 기록이라 두었다.

## 검증

- EditMode 전체: 12-15 11:37, 674개 중 673 통과. 실패 1개는 의도된 빈 채보. 컴파일 오류 0, 로그에 누락 프리팹·스크립트 경고 0.
- 플레이 스모크(`PlayableGameSmokeRunner.Run`, batchmode): Bootstrap, Home, 설정창, 곡 선택까지 통과. 그 뒤 `Music Select did not freeze the equipped NON definition and gauge`에서 멈춘다. 이 검사는 `non`이 Normal 게이지라고 기대하는데 12-14에 `non`을 임시로 Storm에 연결해서 어긋난 것이고, 이번 변경과 무관하다. **그래서 Game 진입과 결과 화면 이동은 스모크로 확인하지 못했다.**
- 검증 완료(12-15 마스터 실플레이): 곡 선택 → Game → 결과 → 곡 선택 흐름, 로드 중 화면. Build Profiles 창의 Game 빌드도 확인했다.

## Next

- 실플레이: Bootstrap에서 Home, 곡 선택에서 Game, 결과에서 곡 선택으로 넘어갈 때 화면이 끊겨 보이지 않는지, 로드가 긴 Game 진입에서 멈춘 화면이 얼마나 보이는지. 연출이 없어서 로드 시간 동안 이전 화면이 그대로 멈춰 있다.
- 스모크의 NON 게이지 검사는 폭풍 캐릭터가 정해져 `non`을 되돌릴 때 같이 맞는다. 그 전에 스모크를 끝까지 돌리려면 검사 값을 Storm 기준으로 바꿔야 한다(마스터 결정).
- `GameFlowBoundaryTests.PreparedSelectedSongWaitsForTransitionOutroBeforeTryingPlayback`은 이름에 Outro가 남았지만 "로드가 끝날 때까지 곡을 시작하지 않는다"를 그대로 검사한다.

## Blockers

- 없음. 마스터 지시로 12-15에 커밋했다(`refactor: remove scene transition visuals`), push 안 함.
