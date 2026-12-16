---
owner: claude
status: review
branch: main
updated: 2026-12-16
---

# 저지연 오디오 (ASIO / FMOD) 조사·설계

조사와 설계만 했다. 코드는 바꾸지 않았다. 구현은 마스터 결정 뒤에 시작한다.

## 결론

- FMOD로 바꾸면 ASIO 출력이 가능하고, 이 프로젝트 규모면 라이선스는 무료 조건에 들 가능성이 높다(아래 조건 확인 필요).
- 다만 **현재 지연이 얼마인지 한 번도 재지 않았다.** 바꾸기 전에 먼저 재야 한다. 재 보고 충분하면 교체가 필요 없을 수 있다.
- 판정 시계는 이미 `DspSongClock` 한 곳으로 모여 있어서 시계 이전 자체는 작다. 큰 일은 음원 재생·로딩·효과음을 FMOD로 옮기는 것과 Game/ChartMaker 양쪽을 똑같이 옮기는 것이다.
- 추천 순서: 1) 지연 측정 2) Unity 설정만으로 줄이기 3) 그래도 부족하면 FMOD Core API(Studio 이벤트 없이)로 교체.

## 현재 구조 (2026-12-16 확인)

- 곡 시계: `Assets/Scripts/ChartCoreDomain/DspSongClock.cs`. 순수 C#이고 "DSP 기준 시각 <-> 곡 시간(ms)" 변환만 한다. Unity를 모른다.
- `AudioSettings.dspTime` / `PlayScheduled` 사용: 6개 파일 19곳.
  - `ChartCoreDomain/DspSongClock.cs` 4 (이름과 주석뿐, Unity 호출 없음)
  - `ChartMaker/ChartCore.cs` 5
  - `ChartMaker/ChartMakerAudioDelay.cs` 1
  - `ChartMaker/ManualTestPlayScene.cs` 3
  - `Gameplay/Core/GamePlay.cs` 4
  - `Gameplay/Settings/SettingsPopupController.cs` 2 (오프셋 자동 보정용 클릭음)
- 효과음: `Gameplay/Effects/HitSoundPlayer.cs`가 `AudioSource.PlayOneShot`. 클립은 `Common/HitSoundClip.cs`에서 `AudioClip.Create`로 만든다.
- 음원 로딩: Game은 `AudioClip` 에셋, ChartMaker는 `UnityWebRequestMultimedia.GetAudioClip`(`ChartCore.cs`).
- 설정: `ProjectSettings/AudioManager.asset`의 `m_DSPBufferSize: 256`, `m_SampleRate: 0`(장치 기본). Game에는 플레이어 오프셋과 오디오 버퍼 크기 설정(실행 시 적용)이 있고, ChartMaker에는 `ChartMakerAudioDelay`(0~500 ms)가 있다.
- 한계: `dspTime`은 믹서 시각이라 출력 장치 지연이 빠져 있다. 믹서 버퍼 추정 약 21 ms(256x4/48000)는 **가정**이고 실제 지연은 측정한 적이 없다([chartmaker-audio-latency.md](chartmaker-audio-latency.md)).
- FMOD 패키지는 없다(`Packages/manifest.json`).

## 선택지

### A. Unity 오디오 유지, 설정만 조정

- 할 일: 지연 측정 도구 추가, DSP 버퍼 기본값 재검토, 기존 오프셋 보정 유지.
- 장점: 구조 변화 없음. 라이선스 없음.
- 한계: Unity 내장 오디오는 Windows에서 WASAPI 공유 모드로 나가는 것으로 보이고, ASIO나 WASAPI 독점 모드를 고르는 공식 설정을 찾지 못했다(검색으로 확인 못 함, 미확정). 그래서 장치 지연은 줄일 수 없고 오프셋으로 맞추는 것만 된다.
- 오프셋으로 맞추면 "노트와 음악의 어긋남"은 해결된다. 해결 안 되는 것은 "키를 누른 뒤 타격음이 늦게 들리는 것"뿐이다.

### B. FMOD Core API로 교체 (추천 후보)

- FMOD for Unity 패키지를 넣되 Studio 이벤트/뱅크는 쓰지 않고 Core API(`FMOD.System`, `Sound`, `Channel`)만 쓴다. 리듬게임에 필요한 것은 음원 1개 스트림, 타격음, 샘플 단위 시계뿐이라 Studio 저작 도구가 필요 없다.
- 출력: Windows 기본은 WASAPI, `FMOD_OUTPUTTYPE_ASIO`("Low latency ASIO 2.0")를 고를 수 있다(FMOD 2.03 문서). ASIO는 드라이버가 버퍼 크기를 정해서 `setDSPBufferSize` 값이 덮일 수 있으니 초기화 뒤 `getDSPBufferSize`로 확인해야 한다(FMOD 문서).
- ASIO는 드라이버가 있는 사용자만 쓴다. 그래서 "기본 WASAPI, 설정에서 ASIO 선택, 실패하면 WASAPI로 되돌림"으로 설계한다.
- Unity 내장 오디오와 FMOD를 동시에 켜 두면 장치를 둘이 잡는다. 교체가 끝나면 Unity 오디오를 끄는 것이 보통이다(Project Settings > Audio > Disable Unity Audio). 그 전까지는 병행 기간이 생긴다.

### C. FMOD Studio 전체 도입

- 이벤트·뱅크·믹서 저작까지 쓴다. 지금 요구(저지연)에 비해 과하다. 곡 음원을 뱅크로 굽는 흐름이 "ChartMaker는 .rd와 임의 음원 파일만 연다"는 원칙과 맞지 않는다. 추천하지 않는다.

## FMOD 라이선스 (fmod.com/licensing, 2026-12-16 직접 확인)

| 등급 | 개발 예산 | 게임당 비용 |
| --- | --- | --- |
| Indie | 60만 달러 미만 | 무료 또는 2,000 달러 |
| Basic | 60만~180만 달러 | 6,000 달러 |
| Premium | 180만 달러 초과 | 18,000 달러 |

- 무료 조건: 연 매출 20만 달러 미만 **그리고** 개발 예산 60만 달러 미만. 둘 중 하나라도 넘으면 Indie 2,000 달러.
- FMOD 로고 표시가 모든 등급에서 필수다. 로고 면제는 Indie에서는 살 수 없다(Basic 6,000 / Premium 12,000 달러).
- 상용 프로젝트는 FMOD 계정에 프로젝트를 등록해야 한다. 무료 조건이면 EULA로 바로 적용된다.
- 배포 권리는 평생, 로열티 없음(게임당 1회 비용).
- "매출"과 "개발 예산"의 정확한 정의는 같은 페이지 FAQ에 있다. 펼친 내용까지는 읽지 못했다. 결정 전에 마스터가 확인해야 한다.
- ChartMaker는 따로 배포하지 않는다(마스터 결정, 2026-12-16). 그래서 비게임 도구 라이선스 문의는 필요 없다. 나중에 배포하기로 바꾸면 그때 FMOD에 물어봐야 한다(비게임은 별도 문의, sales@fmod.com).

## 판정 시계 이전 범위 (B안 기준)

1. 시계 원천 추상화. `AudioSettings.dspTime`을 직접 부르는 곳을 "오디오 시각 제공자" 하나로 모은다. `DspSongClock`은 그대로 둔다(초 단위 double을 받는 변환기일 뿐이다). Shared(ChartCoreDomain)에 인터페이스, Unity/FMOD 구현은 각 실행 환경에 둔다.
2. FMOD 구현. 시각은 `ChannelGroup.getDSPClock`(샘플 수)을 샘플레이트로 나눠 초로 만든다. 예약 재생은 `Channel.setDelay`(샘플 단위)로 `PlayScheduled`를 대체한다.
3. 음원 재생: `GamePlay.cs`, `ChartCore.cs`, `ManualTestPlayScene.cs`의 `AudioSource` 경로를 FMOD `Sound`/`Channel`로 바꾼다. 일시정지, 탐색, 재생 속도(ChartMaker)가 있으면 같이 옮긴다.
4. 음원 로딩: Game의 `AudioClip` 에셋 참조를 파일 경로 기반으로 바꿔야 한다(FMOD는 `AudioClip`을 재생하지 못한다). StreamingAssets 등 배포 위치와 `SongDataAsset`의 음원 참조 방식이 바뀐다. ChartMaker의 `GetAudioClip`은 `createSound`(파일 경로)로 바뀐다. 파형 표시가 `AudioClip.GetData`에 기대고 있으면 그 부분도 바꿔야 한다(미확인).
5. 효과음: `HitSoundPlayer`, `HitSoundClip`(절차 생성 클립)을 FMOD 사운드로.
6. 설정: 출력 방식(WASAPI/ASIO), 장치, 버퍼 설정 UI. 기존 `ApplyAudioBufferSize`와 오프셋 자동 보정(`SettingsPopupController`)을 새 시계로 옮긴다.
7. 그 밖의 `AudioSource` 사용처: `MusicSelectController`(미리듣기), `GameManager`, `GameplayChartSessionController`. Unity 오디오를 끄면 전부 옮겨야 한다.
8. 테스트: 배치(EditMode)에서는 오디오 장치가 없으니 시각 제공자를 가짜로 바꿔 끼울 수 있어야 한다. 기존 `DspSongClock` 테스트는 그대로 통과해야 한다.

## 작업량 (추정, 측정 아님)

- 0단계 지연 측정 도구: 작음. 반나절~1일.
- A안 설정 조정: 작음. 1일 이내.
- B안:
  - 시각 제공자 추상화(동작 변화 없음): 1~2일
  - FMOD 도입 + Game 음원/시계: 3~5일
  - 효과음, 미리듣기, 설정 UI, 오프셋 보정: 3~4일
  - ChartMaker(로딩, 탐색, 파형, Test Play): 4~6일
  - 빌드 2종 확인, 회귀 확인: 2~3일
  - 합계 약 2.5~4주. Game과 ChartMaker를 같이 옮기는 것이 조건이다(한쪽만 옮기면 Preview와 실제 플레이의 시계가 달라진다. AGENTS.md 4절).

## 위험

- 측정 없이 교체하면 효과를 증명할 수 없다.
- ASIO 드라이버가 없는 PC가 대부분이다. ASIO4ALL 같은 래퍼는 지연이 일정하지 않다. 기본값은 WASAPI여야 한다.
- ASIO는 장치를 독점하는 경우가 많아 다른 프로그램 소리가 끊길 수 있다.
- 음원 에셋 방식이 바뀌면 곡 데이터 구조(`SongDataAsset`)와 빌드 크기·로딩이 영향을 받는다.
- FMOD 로고 표시 의무가 생긴다(시작 화면 디자인 영향).
- 클라우드 에이전트는 Unity와 오디오 장치를 못 쓴다. 이 작업의 검증은 전부 마스터 PC에서 해야 한다.

## 마스터 결정 대기

1. ~~먼저 지연을 재 볼지~~ 결정됨: 잰다(2026-12-16). 도구는 아래 "지연 측정 도구".
2. 목표 수치(왕복 몇 ms 이하). 수치는 임의로 정하지 않았다.
3. FMOD 무료 조건 해당 여부(연 매출 20만 달러 미만, 예산 60만 달러 미만)와 로고 표시 수용 여부.
4. ~~ChartMaker 배포 형태~~ 결정됨: 따로 배포하지 않는다(2026-12-16).

## 지연 측정 도구 (2026-12-16 추가)

- 메뉴 `REmind/Audio/Latency Probe` (`Assets/Editor/AudioLatencyProbeWindow.cs`). Play Mode에서만 동작한다.
- 방식: 클릭음 8개를 `PlayScheduled`로 0.5초 간격 예약 재생하고, 마이크로 녹음해서 클릭이 돌아온 시점을 찾는다. 결과는 8개의 중앙값, 최소, 최대.
- **잰 값 = 출력 지연 + 마이크 입력 지연 + 스피커와 마이크 사이 거리.** 출력 지연만 따로 떼지 못한다. 그래서 "실제 출력 지연은 이 값보다 작다"는 상한으로 읽는다. Unity 마이크 입력 지연이 클 수 있다(크기 미측정).
- 마이크 샘플 위치와 오디오 시계의 대응은 여러 번 관측해 가장 덜 늦은 값을 쓴다(`RecordingClock`). 오차는 DSP 버퍼 한 칸(256/48000초, 약 5 ms) 안팎으로 예상하지만 **검증하지 않았다.**
- 클릭 판별: 구간 최고값이 사전 소음 최고값의 4배 미만이면 못 들은 것으로 친다. 시작점은 최고값의 절반에 처음 닿는 샘플. 8개 중 4개 미만이면 결과를 내지 않는다. 이 숫자들은 판별용 기술값이다.
- 계산부는 `Assets/Scripts/Common/AudioLoopbackAnalysis.cs`(순수 C#), 테스트 `AudioLoopbackAnalysisTests` 4개.
- 에디터에서 재는 값이다. 빌드된 게임은 실행 시 버퍼 크기 설정(`AppRoot.ApplyAudioBufferSize`)에 따라 다를 수 있다. 창에 현재 DSP 버퍼가 표시된다.
- 재는 법: 1) 스피커로 소리 출력(헤드폰 불가), 마이크를 스피커 가까이. 2) Unity에서 아무 씬이나 Play. 3) `REmind/Audio/Latency Probe` 열고 마이크 선택 후 Measure. 4) 약 6초 뒤 `Round trip (median)` 값을 읽는다. 2~3번 반복해 값이 비슷한지 본다.
- 검증: EditMode 708/709(의도된 실패 1개만). **창 자체는 실제로 띄워 재 본 적이 없다(미검증).**

## 출처

- https://www.fmod.com/licensing (2026-12-16 확인)
- https://www.fmod.com/docs/2.03/api/core-api-system.html (FMOD_OUTPUTTYPE, setDSPBufferSize)
- https://learn.microsoft.com/en-us/windows/win32/CoreAudio/exclusive-mode-streams (독점 모드 동작)

## Done / Next / Blockers

- Done: 조사, 설계 문서, 지연 측정 도구.
- Next: 마스터가 측정. 그 값으로 목표 수치(2)와 FMOD 여부(3) 결정.
- Blockers: 실제 지연 미측정. Unity 내장 오디오의 독점 모드/ASIO 지원 여부 미확정. FMOD for Unity 설정 화면에서 ASIO를 고를 수 있는지(코드 콜백이 필요한지) 미확인. FAQ의 매출·예산 정의 미확인.
