---
owner: claude
status: review
branch: main
updated: 2026-12-16
---

# 납치 패턴 (곡이 끝나는 순간 히든곡으로 이어 넘어가기)

담당: claude · 곡 목록 표. 미커밋.

## 마스터 결정 (2026-12-16)

1. Lament Rain이 끝나는 시점에 Normal 게이지 70% 이상이면 발동.
2. 음악이 끝나지 않고 연장 곡으로 넘어가며 게임이 끝나지 않는다.
3. 같은 난이도로 넘어간다(Expert -> Expert, Normal -> Normal).
4. Expert로 넘어갔다면 그 아래 난이도도 전부 해금.
5. Designant를 Anomaly로 플레이. 화면 전환이나 끊김 없이 바로 이어서. 그 동안 일시정지 불가.
6. 강제 종료되면 해금하지 않는다. 그래서 해금은 Designant 플레이가 끝날 때.
7. 추상 클래스로 만든다.

## Done

- `SongTakeoverDefinition`(추상 ScriptableObject): 원본 곡, 대상 곡, 선택 항목 `targetGaugeRule`. 조건은 하위 클래스가 `ConditionMet`으로 정한다.
- `GaugeSongTakeoverDefinition`: 필요한 게이지 종류와 최소 게이지 %.
- `Assets/Data/Music Unlock/designant/Takeover.asset`: lament_rain -> designant, Normal, 70. `MusicUnlockLibrary.takeovers`에 등록.
- `MusicUnlockLibrary`: `takeovers`, `FindTakeover`. 원본 곡 하나에 납치 둘이면 무효. 납치 대상 곡의 잠긴 난이도 직접 시작 차단.
- `AppRoot`: `TryFindTakeover`(대상 난이도가 아직 잠겨 있을 때만), `SelectTakeoverSong`, `IsTakeoverPlay`, `SelectedStartHealth`, `LastResultLeftSongLocked`. `PublishResult`가 납치 결과이고 끝까지 재생됐으면 해금.
- `GameFlowController.FinishSong`: 결과 저장 뒤 조건이 맞으면 `TryBeginTakeover`. 씬 안에서 채보·음원·노트 표시를 바꾸고(`DemoPlayController.TrySwitchChart`) 바로 시작. 실패하면 원래대로 결과 화면.
- 원본 곡을 시작할 때 대상 곡 음원을 미리 로드한다(`PreloadSong`).
- 납치 중에는 `Pause`와 빠른 재시작을 막는다.
- `GameResultSnapshot.PlayedToEnd`, `LocalPlayerDataStore.RecordAndSaveResult(..., unlockPlayedSong)`.
- 결과 화면: 납치가 해금 없이 끝났으면 RETRY를 숨긴다(잠긴 곡이라 다시 시작할 수 없다).

## 기존 해금 방식과 겹친 부분

기존에는 designant가 잠겨 있으면 lament_rain 선택 시 Special Hard 게이지가 강제됐다. 그러면 Normal 게이지 조건을 절대 만족할 수 없다. 그래서 `MusicUnlockLibrary.entries`에서 designant의 `Config.asset`을 뺐다. 클래스(`SongUnlockChallengeDefinition`)와 에셋 파일(`Config.asset`, `Rule.asset`), 관련 테스트는 그대로 남겼다. 테스트 하나(`AuthoredChallengeAndBootstrapReferenceUseSpecialHard`)는 등록 상태가 바뀌어 `AuthoredTakeoverReplacesTheSpecialHardChallengeInTheLibrary`로 고쳤다.

## 내가 정한 것 (마스터 확인 필요)

- 게이지는 Lament Rain이 끝난 값과 규칙을 그대로 이어받는다. `Takeover.asset`의 `targetGaugeRule`에 규칙 에셋을 넣으면 그 규칙으로 바뀐다(그 경우 캐릭터 능력은 빠진다).
- Lament Rain 결과는 평소처럼 저장한다(기록, 첫 클리어 보상). 결과 화면은 Designant 것만 나온다. Lament Rain 쪽 첫 클리어·새 스토리 알림은 화면에 나오지 않는다.
- 점수와 콤보는 Designant에서 0부터 다시 센다.
- "플레이 종료"는 곡이 끝까지 재생된 것으로 봤다. 클리어하지 못해도 해금된다. 게이지 실패로 중간에 멈추면 해금되지 않는다.
- 이미 해금된 난이도에서는 다시 납치되지 않는다. Hard까지 해금된 상태에서 Extra를 치면 납치된다.
- 오토 플레이, 연속 도전에서는 납치되지 않는다.
- 빠른 재시작도 막았다(납치된 곡을 무한 재도전할 수 있게 되므로).

## Anomaly 연출 자리 (2026-12-16 추가)

마스터 답: Anomaly는 게이지가 아니라 "스페셜 진입"과 같은 것, 특정 몇몇 곡에만 있는 효과(다른 배경, VFX 등)다.

- 코드에 "스페셜 진입" 구조는 아직 없다(검색 결과 없음). 곡 진입 창(`SongIntroOverlay`)은 씬 전환용 덮개라 재사용 대상이 아니다.
- 자리: `SongTakeoverDefinition.anomalyPrefab`(선택). 프리팹 하나에 그 곡의 Anomaly 배경·VFX를 담는다.
- 동작: 원본 곡을 시작할 때 Game 씬에 숨긴 채로 미리 만들어 두고(`GameFlowController.PrepareAnomaly`, 비활성 부모 `Anomaly` 아래), 넘어가는 순간 켠다. 그 순간에는 생성 비용이 없다. 씬이 끝나면 같이 사라진다.
- **에셋은 없다.** `Takeover.asset`의 칸은 비어 있어서 지금은 화면이 달라지지 않는다. 프리팹을 만들어 칸에 넣으면 된다.
- 기존 배경을 끄는 기능은 없다. 프리팹이 위에 덮는 방식이다. 기존 배경을 꺼야 하면 그때 추가한다.
- 납치가 아닌 곡에도 Anomaly를 쓰게 되면 이 칸을 곡 쪽 데이터로 옮기는 것을 검토한다.

## 검증

- EditMode 전체 711/712(의도된 실패 1개만, 마지막 수정 뒤 13:22 재실행).
- Anomaly 자리 추가 뒤 13:57 재실행: EditMode 711/712, 납치 스모크 통과(임시 프리팹을 빌려 "원본 곡 동안 숨김, 넘어갈 때 표시" 확인).
- 납치 스모크 `SongTakeoverSmokeRunner.Run`(batch): `TAKEOVER_SMOKE_PASSED`. 실제 Game 씬에서 lament_rain hard 시작 -> 곡 끝 강제 -> 씬 유지한 채 designant hard로 교체·시작 -> 게이지 이어받기 -> 일시정지 거부 -> 곡 끝 강제 -> easy·normal·hard만 해금 -> Result 이동까지 확인. 임시 저장 파일을 쓴다.
- 기존 플레이 스모크 통과(`GAME_MASKED_ACCESS_SMOKE_PASSED designant`, `GAME_NON_PLAYMODE_SMOKE_PASSED`, `GAME_PLAYMODE_SMOKE_PASSED`).

## 미검증

- **넘어가는 순간의 멈춤 길이.** 스모크는 곡 끝을 강제로 만들기 때문에 실제 음악이 끊김 없이 이어지는지, 몇 ms 멈추는지는 재지 않았다. 채보는 그 순간에 읽는다(미리 준비하는 구조는 없다).
- 화면: HUD 곡 제목, 게이지 바, 배경·이펙트가 교체 뒤 제대로 바뀌는지 눈으로 본 적 없다.
- 실제 키 입력으로 70%를 넘겨 발동시키는 것.

## Next

- 마스터가 실제로 쳐 보고 멈춤이 거슬리면 "다음 채보 미리 준비" 구조를 검토한다(큰 작업).
- Anomaly 프리팹 제작(배경, VFX).

## Blockers

- 없음. 확인이 필요한 것은 위 "내가 정한 것"과 "미검증"에 있다.
