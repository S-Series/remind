---
owner: claude
status: review
branch: agent/claude-song-intro
updated: 2026-12-15
---

# 곡 진입 연출 창

담당: claude · 곡 진입 창. 마스터 지시(12-15): 곡 선택에서 Game으로 넘어갈 때 곡 정보를 보여 주는 창을 넣는다. 요소는 하나, 애니메이션은 In과 Out 두 개, 씬이 바뀌어도 살아 있는 공용 오버레이.

작업 위치는 worktree `.worktrees/song-intro`(브랜치 `agent/claude-song-intro`)다. 마스터가 원본 폴더를 Unity Editor로 열어 두고 있어서 원본에서는 batchmode를 돌릴 수 없었다. 원본 폴더에는 이 작업의 변경이 없다.

## Done

- 흐름: 곡 선택에서 Play → 창의 In → 다 덮이면 Game을 비동기 로드 → Game이 채보·음원 준비를 마치고 `AppRoot.MarkSceneReady()`를 부름 → 덮인 뒤로 최소 표시 시간(기본 2초, `SceneTransitionController.minimumCoverSeconds`)이 지났으면 Out → Out이 끝나야 `IsTransitioning`이 풀리고, Game은 그 다음 프레임에 `BeginSong`을 부른다. 곡 시계·음악·판정은 Out이 끝나기 전에는 시작하지 않는다(기존 "전환 중에는 시작하지 않는다" 검사를 그대로 쓴다).
- 순서 규칙은 순수 C# `CoverSequence`(In, Hold, Out)에 있다. `SceneTransitionController`가 매 프레임 이를 돌리고 로드와 창을 움직인다.
- 창: `SongIntroOverlay`(`Assets/Prefabs/UI/SongIntroOverlay.prefab`). Bootstrap의 AppRoot 캔버스 맨 아래 자식이라 씬이 바뀌어도 남는다. `Window` 하나에 Animator가 있고 상태는 `In`, `Out` 두 개다(`Assets/Art/Animations/SongIntro.controller`, `SongIntro_In.anim`, `SongIntro_Out.anim`). 스크립트는 상태를 재생하고 끝났는지만 본다. 클립은 Animation 창에서 자유롭게 고쳐도 된다. 조건은 상태 이름 `In`·`Out`을 유지하고 Loop를 끄는 것뿐이다.
- 표시 내용: 곡 제목, 자켓, 난이도(이름·레벨·색), 작곡가, 채보 제작자, BPM(변속이면 `낮은값-높은값`), 최고 점수, 랭크, 클리어 램프, 캐릭터 초상화·이름, 게이지 종류, 노트 속도, 오프셋(판정 / 화면). 팁 문구는 없다.
  - 곡 쪽 값은 곡 선택이 `SongIntroInfo`에 담고, 기록·캐릭터·설정은 `AppRoot`가 채운다.
  - BPM은 카탈로그에 새로 넣었다(`MusicDifficultyEntry.bpmMin/bpmMax`). `MusicCatalogBuilder`가 실행 패키지의 타이밍 구간 전체에서 최소·최대를 구한다. 짧은 구간의 BPM도 범위에 들어간다.
- 다시 쓰기: `SceneTransitionController.TransitionCovered(씬, 준비를 기다릴지)`가 일반 진입점이다. 결과 화면 전환에 쓸 때는 이것을 부르면 된다. 지금 부르는 곳은 곡 선택 → Game 하나다.
- 그대로 둔 것: 결과의 RETRY, 일시정지의 Restart, F5 빠른 재시작은 창 없이 예전처럼 동작한다. 인트로 정보 없이 `TryStartSelectedGame()`을 부르는 경로(스모크 러너)도 창 없이 바로 로드한다.
- 문서: `ARCHITECTURE.md`, `GameOverview.md`, `GameplayStructure.md`, `MIGRATION.md`의 씬 이동 설명을 고쳤다.
- 테스트: `SongIntroTests` 4개(덮이기 전에는 로드하지 않음, 준비 전에는 Out 없음, Out이 끝나야 종료, 빠른 로드에도 최소 시간, BPM·오프셋 표기).

## 검증

- EditMode 전체(worktree, 12-15 13:55): 685개 중 683 통과. 실패 2개 중 1개는 의도된 빈 채보(`GameScene_WiresFullSongAndFlow`)다.
- 나머지 1개는 ChartMaker의 `PathCameraRuntimeTests.CameraTwoClickEndDragUndoAndActualPreviewMatchGame`("Seeking should keep the same ribbons")다. 이 클래스만 다시 돌리면 이번 변경이 있는 상태에서 4번 중 2번 실패, 2번 통과했고 변경을 뺀 상태에서 1번 통과했다. 이번 변경은 ChartMaker 코드를 건드리지 않는다. **들쭉날쭉한 테스트로 보이지만 원인은 확인하지 못했다.**
- 컴파일 오류 0. 프리팹·클립·Bootstrap 연결은 일회성 에디터 스크립트(batchmode)로 만들고 스크립트는 지웠다. 다시 돌리면 손으로 고친 배치를 덮어쓰기 때문이다.
- 화면을 눈으로 본 적은 없다. 실플레이와 빌드는 미검증이다.

## 임시인 것 (마스터가 정하면 바꾼다)

- 배치와 모양 전부. 단색 상자와 글자만 있다. 랭크와 램프는 그림 대신 글자다.
- 난이도 색 5개(easy 초록, normal 파랑, hard 주황, chaos 빨강, extra 보라). 프리팹의 `difficultyColors`.
- In·Out 길이 각 0.45초(페이드와 40px 밀림), 최소 표시 2초.
- 창이 떠 있는 동안 곡 선택의 미리듣기는 씬이 바뀔 때까지 그대로 난다. 전용 효과음은 없다.

## Next

- 실플레이 확인(미검증): 창이 뜨고 사라지는 모습, 첫 노트를 놓치지 않는지, 로드가 길 때와 짧을 때, 창이 떠 있는 동안 키가 먹지 않는지, 곡 로드 실패 때 창이 걷히고 오류 화면이 보이는지.
- 병합 뒤 원본 폴더에서 `REmind/Music/Rebuild Catalog`를 한 번 돌린다. 이 브랜치의 `MusicCatalog.asset`은 커밋된 채보 기준이고, 마스터의 미커밋 `super_ambulance/Extra.rd`는 반영되지 않았다.

## Blockers

- 없음. 커밋과 병합은 마스터 지시 대기.
