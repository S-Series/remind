---
owner: claude
status: review
branch: main
updated: 2026-12-14
---

# 설정창 확장 (화면 탭, 예약 키, 옵션 패널, 자동 보정, 오디오 버퍼)

담당: claude · 설정창. 다른 PC 리듬게임(osu!, vivid/stasis, Muse Dash, DJMAX RESPECT V)의 설정 항목을 참고해 마스터가 12-14에 확정한 범위를 구현했다.

## 마스터 결정 (12-14)

- 화면 탭: 화면 모드(테두리 없는 전체 화면 기본 / 전체 화면 / 창), 해상도(기본 모니터 해상도), 프레임 제한(수직동기화 / 60 / 120 / 144 / 240 기본 / 480 / 무제한), FPS 표시(기본 끔). 수직동기화는 프레임 제한 한 줄에 합친다.
- 예약 키: F10, Esc, Tab, Enter, 숫자패드 Enter, 방향키만 레인 키로 못 쓴다. Space, Shift, F, R, T, Q, E는 곡 선택에서만 쓰므로 막지 않는다(좌우 Shift는 기본 레인 9·10 키).
- 오른쪽 Shift 옵션 패널: 노트 속도, 오디오 오프셋, 화면 보정, 판정 타이밍 표시 4줄. 설정창과 같은 값.
- 추가: 오프셋 자동 보정, 모든 설정 초기화, 오디오 버퍼 크기. 언어는 이번에 뺀다(글자가 코드에 한국어로 박혀 있어 번역 기반부터 필요).
- ASIO(DJMAX가 2022년 FMOD 전환과 함께 지원)는 Unity 기본 오디오로 불가. FMOD 전환이 필요한 별도 작업으로 코디네이터가 마스터와 정한다.

## Done

- `GameSettings` v5: displayMode, resolutionWidth/Height(0 x 0 = 모니터 해상도), frameLimit(0 = 수직동기화, -1 = 무제한), showFps, audioBufferSize(0 = 프로젝트 기본 256). v4 파일은 기본값으로 올라온다. `ResetAll`, `IsReservedBinding` 추가.
- `GameSettingsItems`: "화면" 탭(4줄), 게임플레이 탭에 "오프셋 자동 보정"·"모든 설정 초기화", 오디오 탭에 "오디오 버퍼". 옵션 패널 줄 목록은 `PlayOptionIds`.
- `DisplaySettingsApplier`: 실행 시와 설정 변경 시 해상도·화면 모드·수직동기화·프레임 제한을 적용한다. 에디터에서는 창 크기를 건드리지 않는다. `FpsOverlay`는 FPS 표시를 켰을 때만 AppRoot에 붙는다.
- 오디오 버퍼는 실행할 때만 적용한다(`AppRoot.ApplyAudioBufferSize`). 중간에 바꾸면 Unity가 모든 소리를 다시 불러와야 하기 때문이다.
- 옵션 패널: 새 창을 만들지 않고 `SettingsPopupController.Open(..., onlyIds)`로 같은 팝업을 4줄만 보이게 연다. 곡 선택에서 오른쪽 Shift로 열고 오른쪽 Shift나 Esc로 닫는다(`AppRoot.TryOpenPlayOptions`, `MusicSelectController.OpenPlayOptions`). 제목은 "OPTIONS · 플레이 옵션"으로 바뀐다.
- 오프셋 자동 보정: 120BPM 박자 소리(코드로 만든 클릭)를 틀고 아무 키나 16번 누르면 가장 가까운 박자와의 차이의 중앙값을 오디오 오프셋으로 저장한다. 계산은 `OffsetCalibration`(순수 C#). 입력 시각은 게임 판정과 같은 방식(입력 시각 + dsp 차이)으로 잰다. 보정 중에는 `AppRoot.MusicGain`이 0이 되어 곡 미리듣기가 꺼진다.
- 모든 설정 초기화는 3초 안에 두 번 눌러야 실행된다.
- `SettingsPopupPrefabBuilder`에 제목 연결을 추가했다. 프리팹은 다시 만들지 않았고, 기존 프리팹은 팝업이 이름(`SettingsPanel/Heading`)으로 찾는다.

## 검증

- EditMode 전체: 12-14 16:06, 668개 중 667 통과. 실패 1개는 의도된 빈 채보(`GameScene_WiresFullSongAndFlow`). 컴파일 오류 0.
- 검증 완료(12-15 마스터 실플레이): 해상도·화면 모드·프레임 제한 전환(빌드), 오디오 버퍼 128에서 소리, 오른쪽 Shift 패널, F10 설정창. 마스터가 전부 검증 완료로 넘기라고 했다. FPS 표시 위치와 자동 보정 결과 값은 확인 목록에 따로 적혀 있지 않았다.

## Next (마스터 실플레이 확인)

- 빌드에서 화면 모드 3종과 해상도 전환. 에디터에서는 창이 바뀌지 않는 것이 정상이다.
- 자동 보정을 여러 번 해서 값이 비슷하게 나오는지, 그 값으로 실제 판정이 맞는지. Home 배경 음악이 보정 중에 꺼지는지는 확인하지 않았다(곡 미리듣기만 `MusicGain`을 따른다).
- 오디오 버퍼를 128로 했을 때 소리 끊김 여부.
- 옵션 패널은 설정창 틀 그대로다. 곡 선택 위에 얹는 작은 패널 모양과 캐릭터 바꾸기는 배치를 정한 뒤에 한다. 곡 선택 화면에 오른쪽 Shift 안내 글자는 없다.
- 미룬 후보: 언어, 배경 밝기, 좌우 반전, 창 비활성 시 자동 일시정지, ASIO(별도 작업).
- `ui-flow-decisions.md`의 "지금의 설정창" 절과 `ScreenFlow.md`는 고치지 않았다.

## Blockers

- 없음. 커밋은 마스터 지시 대기.
