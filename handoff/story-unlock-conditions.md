---
owner: claude
status: review
branch: main
updated: 2026-12-14
---

# 스토리 해금 조건 추상화

스토리 항목이 열리는 조건을 조합 가능한 규칙으로 만든다. 마스터 결정(12-14): 스토리만 Arcaea식(월드 맵 없음, 곡은 처음부터 열림, 특정 곡 클리어로 이야기 항목이 열림). 히든이나 "특정 난이도 이상 클리어" 같은 변칙 조건이 들어갈 예정이라 조건을 인터페이스로 분리했다.

## Done

- `Assets/Scripts/Gameplay/Story/IStoryUnlockCondition.cs`: 조건 인터페이스 `IStoryUnlockCondition`과 조건이 물어볼 수 있는 플레이어 사실 `IStoryUnlockFacts`.
- `Assets/Scripts/Gameplay/Story/StoryUnlockConditions.cs`: `SongClearedCondition`(아무 난이도 또는 지정 난이도 이상 클리어), `HiddenSongRevealedCondition`(히든곡 공개 여부), `AllOfCondition`, `AnyOfCondition`. 난이도 순서는 기존 `SongUnlockDifficultyOrder`를 쓴다(새로 만들지 않음).
- `Assets/Scripts/Gameplay/Story/PlayerDataStoryUnlockFacts.cs`: `LocalPlayerDataStore`의 클리어 기록과 해금 상태로 사실을 답하는 어댑터. 저장 형식은 바꾸지 않았다.
- 테스트: `StoryUnlockConditionTests`(8개, Unity 없이 성립), `PlayerDataStoryUnlockFactsTests`(3개, 저장소 사용).
- 기존 파일은 고치지 않았다. 새 파일만 추가.

## Next

- 스토리 항목 데이터(항목 ID, 본문, 조건)를 Unity에서 작성하는 방법을 정한다. 후보: 조건 종류마다 ScriptableObject 에셋을 두고 위 클래스로 변환(추천, 커스텀 에디터 불필요), 또는 `[SerializeReference]`(타입 선택용 에디터 필요). Unity에서 Inspector를 확인해야 해서 이번에는 넣지 않았다.
- 마스터 결정(12-14): "히든"은 둘 다다. (1) 히든곡 해금을 조건으로 쓴다(`HiddenSongRevealedCondition`, 구현됨). (2) 항목 자체나 조건을 화면에서 가리는 표시 방식을 둔다. 곡의 `SongHiddenType`(Masked·Puzzle·Invisible)과 같은 3단계를 항목에도 두되, 스토리 화면을 만들 때 붙인다(미구현).
- 잠긴 항목에 보여 줄 조건 문구(곡 제목이 필요하므로 화면 쪽 책임).
- 읽은 항목 저장, 스토리 목록·읽기 화면, 결과 화면의 "새 이야기 열림" 알림.
- 새 조건 종류(랭크, 풀콤보, 캐릭터 등)는 `IStoryUnlockCondition` 구현 하나와 필요 시 `IStoryUnlockFacts` 질문 하나를 추가한다.

## Blockers

- 없음

## 검증

- 검증(2026-12-14 12:07, 마스터 PC, Unity 6000.3.15f1, `Tools\Run-EffectBaseline.ps1`): EditMode 635개 중 634 통과. 실패 1개는 의도된 빈 채보 `EffectBaselineTests.Acceptance("GameScene_WiresFullSongAndFlow")`. `StoryUnlockConditionTests` 8/8, `PlayerDataStoryUnlockFactsTests` 3/3 통과. 이 실행에는 작업 트리의 다른 미커밋 변경(롱노트 틱, 폭풍 게이지 바)도 함께 들어 있었다.
- `ff3a4b3`에 커밋됨(push 전). 미검증: 빌드. 이 코드는 아직 어떤 화면에서도 호출하지 않으므로 실제 플레이로 확인할 동작은 없다.
