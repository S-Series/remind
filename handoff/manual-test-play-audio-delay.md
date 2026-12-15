---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# Manual Test Play에 오디오 지연 보정 적용

[ChartMaker 소리 밀림 조사](chartmaker-audio-latency.md)의 후속이다. Manual Test Play도 같은 밀림이 있어서 같은 보정값(`ChartMakerAudioDelay`)을 적용했다.

## 확인한 것

- `ManualTestPlayScene`은 화면(`LateUpdate`)과 입력 시각(`QueueInput`)을 모두 `AudioSettings.dspTime` 그대로 계산했다. 출력 지연 보정이 없다.
- 결과 1: 화면이 소리보다 출력 지연만큼 앞선다(ChartMaker 재생과 같은 증상).
- 결과 2: 소리에 맞춰 누르면 입력이 출력 지연만큼 Late로 판정된다.
- 실제 화면과 소리로 확인한 것은 아니다. 코드로 판단했다.

## Done

- `Assets/Scripts/ChartMaker/ManualTestPlayScene.cs` `StartAttempt`: 음악은 믹서 시계(`dspNow + 0.2초`)에 예약하고, 화면·입력·판정·이펙트가 쓰는 `clock`의 기준점만 `ChartMakerAudioDelay.Load()`만큼 늦췄다. 나머지 코드는 그대로다.
- 보정값은 ChartMaker Playback 메뉴에서 맞춘 값을 같이 쓴다(PlayerPrefs). 시도를 시작할 때마다 읽는다.
- 판정 뒤에 나는 히트음(`PlayOneShot`)은 그대로다. 누른 뒤 출력 지연만큼 늦게 들리는 것은 그대로다.

## 의존

- **소리 밀림 스레드의 미커밋 파일 `ChartMakerAudioDelay.cs`가 있어야 컴파일된다.** 그쪽을 먼저 커밋하거나 같이 커밋한다. 그쪽 파일은 건드리지 않았다.

## 검증

- 컴파일과 EditMode 전체: 아래 work-log 줄의 숫자 참조.
- 미검증: 실제 화면과 소리, 판정 쏠림. `ManualTestPlaySmoke`는 씬을 dirty로 만드는 격리 체크아웃용이라 이 폴더에서는 돌리지 않았다.

## Next

- 마스터: Playback 메뉴에서 보정값을 맞춘 뒤 Manual Test Play에서 화면·판정이 소리와 맞는지 확인.

## Blockers

- 없음. 미커밋.

## 바뀐 파일

- `Assets/Scripts/ChartMaker/ManualTestPlayScene.cs`
- `handoff/manual-test-play-audio-delay.md`, `handoff/work-log.md`(한 줄)
