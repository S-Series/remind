---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# ChartMaker 재생 때 소리가 화면보다 늦게 들림

담당: claude · ChartMaker 오디오. 조사만 했고 코드 변경은 없다. 고칠 방법은 마스터 선택 대기.

## 조사 결과

- 재생 시계는 `AudioSettings.dspTime`이다. `ChartCore.StartTestPlayCore`가 `PlayScheduled(dspNow + 0.2초)`로 예약하고 `DspSongClock`으로 곡 시간을 계산한다. 재생선·스크롤·스펙트럼 위치 모두 이 시계 하나를 따른다(`ChartCore.Update` -> `SetTestMs` -> `ChartTestPlay.ApplyTimelinePosition`).
- 스펙트럼은 재생 중인 클립의 샘플을 `GetData`로 그대로 읽어 그린다. 그래서 스펙트럼과 채보 위치는 서로 맞는다. mp3 앞 패딩이나 임포트 설정은 이 증상과 무관하다.
- dspTime은 "믹서가 지금 만들고 있는 소리"의 시각이다. 그 소리가 이어폰에서 나오는 것은 출력 지연만큼 뒤다. ChartMaker에는 이 지연을 빼는 보정이 없다. 화면이 출력 지연만큼 앞선다.
- Game도 같은 시계를 쓰지만 설정창 오프셋으로 맞춘다. ChartMaker는 `AppRoot`와 `GameSettings`를 쓰지 않으므로 오프셋·자동 보정·오디오 버퍼(12-14) 어느 것도 적용되지 않는다. 버퍼는 프로젝트 기본 256이다.
- 히트음은 `ChartTestPlay`에서 `PlayOneShot`이다. 곡과 같은 출력 경로라 곡과는 거의 맞고, 화면과만 어긋난다.

## 미검증

- 실제 지연 ms는 재지 못했다. 이 폴더로 Unity Editor가 열려 있어(`Temp/UnityLockfile`) 두 번째 Unity를 띄울 수 없었다.
- 계산상 믹서 버퍼만 256 x 4 / 48000 = 약 21ms(버퍼 개수 4와 48kHz는 가정). Windows 공유 모드와 장치 지연이 더해진다. 합계는 추정이다.
- Game은 mp3를 Vorbis로 임포트한 에셋을, ChartMaker는 mp3를 실행 중에 직접 디코드한다. 둘의 앞머리 샘플 수가 같은지는 확인하지 않았다.

## Done (12-15, 마스터가 "지연 보정값을 넣자"로 선택)

- `ChartMakerAudioDelay`(새 파일): 보정값 범위 0~500ms, 5ms 단계, PlayerPrefs `REmind.ChartMaker.AudioDelayMs` 저장. 저장값이 없으면 자동값 = Unity 믹서 버퍼(`GetDSPBufferSize` 길이 x 개수 / 출력 샘플레이트).
- `ChartCore`: 화면 시계(`AudioMs`, `HasReachedScheduledStart`)를 dspTime에서 보정값만큼 뺀 시각으로 계산한다. `SetAudioDelayMs`, `ResetAudioDelayToAuto`, `TryGetMixerAudioMs` 추가. 재생 중에는 값 변경을 거부한다(화면 시간이 뒤로 가면 EffectRunner가 실패하기 때문).
- `ChartTestPlay`: 히트음을 화면 큐에서 떼어 `Update`에서 믹서 시계로 따로 울린다. 화면만 늦추면 히트음이 곡보다 보정값만큼 늦게 들리기 때문이다. 노트 숨김과 히트 이펙트는 화면 시계 그대로다.
- Playback 메뉴(`ChartMakerTopMenu.uxml`, `ChartMakerTopMenuController`)에 `Audio Delay +5 ms (now N ms)`, `Audio Delay -5 ms`, `Audio Delay: Auto (N ms)` 세 줄. 눌러도 메뉴가 닫히지 않는다. 재생 중에는 꺼진다.
- 채보 파일, rmp, Game에는 영향 없다. Manual Test Play(`ManualTestPlayScene`)는 고치지 않았다.
- 테스트 `ChartMakerAudioDelayTests` 3개 추가.

## 검증

- Unity 번들 csc로 ChartMaker 어셈블리 소스만 따로 컴파일해 오류 0 확인.
- 미검증: EditMode 실행, ChartMaker 실제 화면과 소리. 이 폴더로 Unity Editor가 열려 있어 batch 실행을 못 했다. 새 파일 2개의 `.meta`는 Editor가 새로고침하면 생긴다.

## Next

- 마스터: ChartMaker에서 Playback 메뉴로 값을 조절하며 스펙트럼과 소리가 맞는 ms 찾기. 자동값은 믹서 버퍼만 반영해 실제보다 작을 가능성이 높다.
- EditMode 전체 실행.
- Manual Test Play에도 같은 보정이 필요한지 결정.

## Blockers

- 없음. 확인하지 못한 것은 "미검증"과 "검증"에 있다.
