---
owner: claude
status: review
branch: main
updated: 2026-12-17
---

# 곡별 스크립트(SongScript)

곡마다 전용 규칙, 발동 조건, 연출을 코드로 쓰는 기반 클래스를 만들고, 기존 납치(lament_rain → designant)를 그 위로 옮긴다.

## 마스터 결정 (2026-12-17)

- 위치: 채보 옆 곡 폴더(`Assets/Data/Music/<곡 ID>/`). 곡당 스크립트 하나, 난이도는 인자로 받는다.
- 형태: ScriptableObject가 아닌 순수 추상 클래스. 곡 ID는 `[SongScript("곡 ID")]`로 잇는다.
- 규칙 우선순위: 캐릭터 규칙 위에 곡 규칙을 얹고, 겹치면 곡이 이긴다. 완전히 덮을 수도 있다.

## Done

- `Assets/Scripts/Gameplay/SongScript.cs`: `SongScript`(추상), `SongScriptAttribute`, `SongPlay`(스크립트가 보는 판 정보), `SongScripts`(컴파일된 스크립트를 곡 ID로 찾음. 리플렉션은 처음 한 번).
- `Assets/Data/Music/REmind.Gameplay.asmref`: 곡 폴더의 `.cs`를 Game 어셈블리에 넣는다(ChartMaker 빌드에는 안 들어감).
- `lament_rain/LamentRain.cs`(Normal 게이지 70% 이상이면 designant로), `designant/Designant.cs`(다른 곡에서 넘어왔을 때만 연출을 켬).
- `SongDataAsset.presentationPrefab` 칸 추가. `GameFlowController`가 숨긴 채 만들어 `SongPlay.Presentation`으로 넘긴다.
- `GameFlowController`: 시작마다 스크립트를 새로 만들고 `OnSongStarted`·`OnJudgement`·`OnSongEnded`를 부른다. 곡 규칙 세션은 가장 늦은 순서로 등록한다(`int.MaxValue`). 스크립트 예외는 로그만 남긴다.
- `AppRoot`: 납치 대상을 `SongScripts.NextOf`로 찾는다. 다음 곡으로 지목된 곡의 잠긴 난이도 직접 시작을 여기서 막는다. `ReplacesCharacterRule` 곡은 캐릭터 없이 선택한다.
- 삭제(이유: 같은 규칙을 두 군데 두지 않기 위해): `SongTakeoverDefinition.cs`, `GaugeSongTakeoverDefinition.cs`, `Music Unlock/designant/Takeover.asset`, `MusicUnlockLibrary.takeovers`와 `FindTakeover`.
- 테스트: `SongUnlockChallengeIntegrationTests`의 납치 테스트를 스크립트 기준으로 고침. `TwoTakeoversFromOneSourceMakeTheLibraryInvalid`는 삭제(곡당 스크립트 하나에 `NextMusicId` 하나라 그 상황이 구조적으로 불가능). `EverySongScriptStartIsANewObject`, `DesignantShowsItsPresentationOnlyWhenEnteredFromAnotherSong` 추가.
- `Assets/Editor/SongTakeoverSmokeRunner.cs`: Anomaly를 designant SongData의 연출 프리팹 칸에 빌려주도록 수정.
- 문서: `MusicContent.md`, `ARCHITECTURE.md`, `EffectGimmickGuide.md`.
- 채보 이벤트(2026-12-17): 공용 이펙트 `song.event`(`SongEventEffect`, 파라미터 `name`)를 추가했다. `EffectSessionContext.RaiseSongEvent` → `GameplayChartEffectController.SongEventRaised` → `SongScript.OnChartEvent(play, name)`. ChartMaker Preview에서는 듣는 쪽이 없어 아무 일도 없다. 테스트 `EffectRuntimeTests.SongScriptEvent_HandsItsNameToTheAppOnceAndIsANoOpWithoutOne`.

## Next

- 곡 규칙(`CreateRuleSession`)과 `ReplacesCharacterRule`을 실제로 쓰는 곡이 아직 없다. 첫 곡을 만들 때 실제 플레이로 확인.
- designant 연출 프리팹, designant 채보, Lament Rain 채보의 `Song takeover point`는 마스터 작업.

## Blockers

- 미검증: 실제 플레이에서의 납치(채보에 `song.takeover`가 아직 없음), 연출 프리팹 표시, `SongTakeoverSmokeRunner` 실행, Game 빌드(IL2CPP에서 스크립트 클래스가 스트리핑되지 않는지. `[RequireDerived]`를 붙여 두었음).
