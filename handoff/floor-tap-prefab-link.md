---
owner: claude
status: review
branch: main
updated: 2026-12-11
---

# Floor 단타 프리팹 연결 맞추기

ChartMaker 우측 미리보기와 실제 게임이 Floor 단타(Scratch)를 서로 다른 프리팹으로 그리던 것을 맞춘다.

## Done

- 조사: `ChartMaker.unity`의 우측(In-Game) 프리팹 5종은 모두 `Prefabs/Notes/InGame`의 `_IG` 프리팹이다. `_CM` 프리팹이 우측에 연결된 곳은 없다.
- 어긋난 곳은 Floor 단타 하나였다. 미리보기는 `Floor_IG`, `Game.unity`와 `TestPlay.unity`는 `Legacy/InGame/Scratch`.
- `Game.unity`, `TestPlay.unity`의 `scratchNotePrefab`을 `Floor_IG`로 바꿨다(2026-12-11 마스터 지시).
- `PlayableGameSceneBuilder`의 프리팹 경로를 실제 파일 이름으로 고쳤다(`InGame/Tap_IG`, `InGame/Air_IG`, `InGame/Floor_IG`). 이전 경로(`Ingame/Tap`, `Ingame/Air`, `Ingame/Floor`)는 파일이 없어 실행하면 예외가 났다. Scratch도 `InGame/Floor_IG`로 맞췄다.
- 저장된 채보 20개의 롱노트 Start/End 짝 검사: 문제 0건.

## Next

- 미검증: Unity 컴파일, EditMode, 실제 화면(Game, Test Play에서 Floor 단타 모양). 마스터 PC에서 확인 필요.
- 커밋 안 함. 추천 커밋: `fix: use Floor_IG for floor taps in Game and TestPlay` (위 3개 파일 + 이 문서).
- `Legacy/InGame/Scratch.prefab`은 이제 씬에서 쓰지 않는다. `FloorLineMidpointTests`가 아직 불러오므로 지우지 않았다.
- `super_ambulance/Extra`의 Knob 경로가 42900/43200, 47700/48000, 52500/52800에서 끊겨 새로 시작한다. 의도인지 미확인.

## Blockers

- 없음
