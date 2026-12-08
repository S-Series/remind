# W1 기준선 검증 결과 (2026-12-08)

대상: 로컬 `main` `bd4d85b` (원격 `d51cbef` + 미푸시 커밋 5개) 와 이 문서의 수정 커밋.
환경: 마스터 PC, Unity 6000.3.15f1, Library 없이 첫 임포트, 모두 batchmode 실행.
로그와 XML: `Logs/W1/` (git 미추적), 빌드 산출물: `Logs/ProductBuilds/`.

## 요약

| 항목 | 결과 |
|---|---|
| 컴파일 | 에러 0 |
| EditMode 전체 | 565개 중 554 통과, **11 실패** (11개 모두 `d51cbef`에서도 동일하게 실패) |
| 두 곡 smoke (`PlayableGameSmokeRunner.Run`) | 통과 (`GAME_PLAYMODE_SMOKE_PASSED`) |
| `ManualTestPlaySmoke` | 통과 |
| Play(Game) Windows 빌드 | 성공, `REmind.ChartMaker.dll` 없음 |
| Chart(ChartMaker) Windows 빌드 | 성공, `REmind.Gameplay.dll` 없음 |

**완료 기준 "EditMode 실패 0"은 아직 충족하지 못했다.** 남은 11개는 미푸시 5커밋과 무관한
기존 실패다(아래 분류).

## 미푸시 5커밋의 영향

- 같은 Library에서 `d51cbef`를 EditMode로 돌린 결과 557개 중 11 실패. HEAD의 실패 목록과 동일.
- 5커밋이 새로 만든 실패는 2개뿐이었다. `d601e44`가 추가한
  `SongPurchaseAndUnlockPersistenceTests`의 fixture가 해금 도전 시도에 필요한
  Special Hard 게이지(Hard + `useSpecialHardGauge`)를 켜지 않아 생성자에서 예외가 났다.
  제품 코드는 그대로 두고 fixture만 수정했다. 이후 9개 모두 통과.
- 구형 포맷 리더 삭제(`bd4d85b`)와 단순화 커밋(`73212a7`, `0433013`)은 실패를 만들지 않았다.

## 이번에 고친 것 (모두 제품 동작 변경 없음)

1. `SongPurchaseAndUnlockPersistenceTests`: 위 fixture 수정.
2. `PlayableGameSmokeRunner`: Masked 곡 차단 확인이 예전 `Debug.Log` 안내를 기다렸다.
   현재 코드는 안내를 `GameNoticePopupController` 팝업으로 띄운다. 팝업의 제목·본문을
   확인하고, 확인 후 팝업을 닫은 뒤 다음 프레임부터 기존 흐름을 이어 가도록 바꿨다.
   Masked 확인은 실행당 한 번만 한다.
3. `ManualTestPlaySmoke`: 새 batchmode 에디터에서 Unity Search 시작 인덱싱
   (`UnityEditor.Search.SearchInit.IndexationOnStartup`)이 내부 예외를 던져 smoke가
   실패로 기록했다. 이 스택의 예외만 무시한다. ChartMaker 코드와 무관한 에디터 내부 예외다.
4. `designant/hard.rd`, `i/hard.rd` → `Hard.rd` (meta 포함, GUID 유지).
   `SongChartFiles`가 파일명을 대소문자 구분으로 비교해 Game 빌드의
   `MusicCatalogBuilder.Rebuild`가 `Unsupported song chart filename`으로 멈췄다.

## 남은 EditMode 실패 11개 분류 (`d51cbef`부터 존재)

| 묶음 | 테스트 | 확인한 원인 |
|---|---|---|
| Knob 경로 전환 후 테스트 미갱신 (5) | `CenterTapInputRouterTests` 4개, `NoteFieldPlacementTests.GameplayKnobEndpoints…` | `ChartDocument.Notes`에 넣은 Knob은 컴파일 시 KnobPath로 옮겨져 `Snapshot.Notes`가 비어 있다(직접 확인: notes=0, paths=1). 테스트는 예전 Knob 노트 모델을 가정한다. |
| 콘텐츠 (1) | `EffectBaselineTests.Acceptance("GameScene_WiresFullSongAndFlow")` | 카탈로그의 `super_ambulance` easy·normal·hard·chaos 4개 채보가 노트 0개. 검사는 모든 난이도에 노트가 있어야 한다고 요구한다. |
| 의도된 기능 변경 후 테스트 미갱신 (1) | `SettingsSpaceTapTests.OverlayToggle…` | `SettingsMenuController.SetSpaceTapEnabled(true)`가 "Space Tap is unused by left/right Floor notes." 안내만 띄우고 저장하지 않는다. 테스트는 켜기 저장을 기대한다. |
| 미검증 신규 테스트 (1) | `MusicSelectScrollTests` | 12-07 추가, 실행 기록 없음. 단독 실행에서도 씬 로드 후 `MusicSelectController`를 찾지 못해 NRE. |
| 연쇄 실패 (1) | `HomeMenuActionsTests.StoryClick…` | 단독 실행 시 통과. 앞의 `MusicSelectScrollTests`가 실패하며 PlayMode를 남겨 "Editor is already in PlayMode". |
| 순서 의존 (1) | `GameRuleSessionConfigTests.CompletedRetry…` | 단독(관련 묶음) 실행 시 통과. 전체 실행에서만 실패. 다른 테스트가 남긴 상태로 추정, 미확정. |
| 원인 미확정 (1) | `ColliderNotePickingTests.DragStartUsesThePressedCollider…` | 단독 실행에서도 실패. 드래그 임계 이후 눌린 Collider를 잃는다. 조사 안 함. |

## 후속 정리 (2026-12-08, 마스터 결정 반영)

EditMode **565개 중 560 통과, 5 실패**. 테스트만 바꿨고 제품 코드는 그대로다.

- 갱신 6개: Space는 더 이상 판정에 쓰지 않는다(마스터 확정). 중앙 Hold는 컴파일 시 왼쪽
  Floor Long(lane 8)으로 바뀌므로 `CenterTapInputRouterTests` 4개는 "Space로는 판정되지 않고
  Shift→Space 교대도 Hold를 유지하지 않는다"로, `SettingsSpaceTapTests`는 "켜기는 거부되고
  예전 저장값은 끌 수 있다"로 바꿨다. `NoteFieldPlacementTests`는 삭제된
  `DemoPlayController.BuildKnobPathPoints` 대신 공용 `KnobPathView.BuildPlayablePoints`로
  경로 좌표를 검사한다(Gameplay 테스트 asmdef에 `REmind.Presentation` 참조 추가).
- 남긴 실패 5개:
  - `GameScene_WiresFullSongAndFlow`: **의도된 알려진 실패.** 빈 채보는 없어져야 하므로 검사를 완화하지 않는다.
  - `GameRuleSessionConfigTests`, `MusicSelectScrollTests`, `HomeMenuActionsTests`(연쇄):
    테스트마다 쓰는 환경(PlayMode 진입, 전역 상태)이 달라 생기는 간섭. 환경 통일 때 함께 정리한다.
  - `ColliderNotePickingTests.DragStart…`: 노트를 눌러 끌기 시작할 때 그 노트를 집는지 보는 검사.
    원인 미확정. 참고로 ChartMaker 코드에는 드래그로 여러 노트를 고르는 박스 선택 기능이 없다.
    선택은 항상 한 개이고, 빈 곳 드래그는 배치 쪽에서 아무 일도 하지 않으며, 채보 영역의
    `ScrollRect`(세로 스크롤, 관성 켬)가 드래그를 받으면 스크롤된다.

## 기타 관찰

- `com.coplaydev.unity-mcp` 패키지가 git URL이라 PATH에 git이 없으면 임포트가 실패한다.
  이번 실행은 GitHub Desktop 내장 git을 PATH에 넣어 해결했다. Unity Hub로 열 때도 같은 문제가 난다.
- `ReMind_Transition_Main.mov` 임포트 시 Windows Media 코덱 오류(0xc00d5212). 빌드는 성공했지만
  이 영상이 실제로 재생되는지는 확인하지 않았다.
- Unity가 임포트·빌드 중 폰트 SDF, URP 설정, ProjectSettings 등을 재직렬화했다. 이 변경은
  커밋하지 않고 작업 트리에 남겨 두었다.
- 실제 키 입력·화면 확인은 하지 않았다(W4 범위).
