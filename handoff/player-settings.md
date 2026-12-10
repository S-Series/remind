---
owner: claude
status: done
branch: main
updated: 2026-12-10
---

# 플레이어 설정 저장소 + 공용 설정 팝업

노트 속도, 화면 보정, 판정 보정, Early/Late 표시 등을 한 곳에 저장하고, 홈·곡 선택·일시정지에서 같은 팝업으로 바꾼다. 저장소는 나중에 클라우드로 바꿀 수 있게 인터페이스 뒤에 둔다.

## Done

- `GameSettings` (구 `LocalGameSettingsStore`): 형식·검증·마이그레이션(v3 -> v4) 담당. 새 항목 noteSpeed(1~20, 기본 7.5), visualOffsetMs(±200), timingDisplay(Off / EarlyLate / Milliseconds, 기본 EarlyLate).
- `IGameSettingsStorage` + `LocalFileGameSettingsStorage`: 저장소는 문자열만 옮긴다. 클라우드 구현은 없음.
- `GameSettingsItems`: 팝업 행의 유일한 등록처(게임플레이 / 오디오 / 조작).
- `SettingsPopupController` + `SettingsRowView` + `SettingsPopup.prefab` (`ReMind/Build Settings Popup` 빌더로 생성). Bootstrap의 AppRoot에 연결, Game 일시정지에 Settings 버튼, MusicSelect에 `설정 (O)` 버튼과 O 키.
- 연결: 노트 속도는 곡 진입 시 적용, 화면 보정은 화면(카메라·경로)만 이동하고 판정은 그대로, 판정 텍스트는 표시 모드를 따른다.
- EditMode: 594 중 593 통과. 실패 1은 기존 의도된 `EffectBaselineTests.Acceptance("GameScene_WiresFullSongAndFlow")`.

## Next

- 2026-12-10 마스터 실플레이로 설정창 정상 확인. main에 병합됨. 구 설정창 삭제도 커밋됨.
- 실제 화면 세부: 팝업 레이아웃, 일시정지 Settings 버튼 위치, 곡 선택 설정 버튼 위치, `<` `>` 글리프, 키보드 이동·Esc 닫기.
- `PlayableGameSmokeRunner` 설정 단계 미실행.
- 노트 속도·판정 보정·레인 키는 일시정지 중 바꿔도 Restart로는 반영되지 않고 다음 곡부터 적용된다.
- 구 설정창(`SettingsMenuController`, `SettingsOverlay.prefab`, `SettingsOverlayPrefabBuilder`, `SettingsSpaceTapTests`)은 삭제했다. 작업 트리에 미커밋. 삭제 후 EditMode 593 중 592 통과(테스트 1개가 같이 빠져 총수가 1 줄었다). Space Tap 끄기 전용 동작은 `GameSettingsItemsTests`가 검증한다.

## Blockers

- 없음
