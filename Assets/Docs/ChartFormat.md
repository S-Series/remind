# Chart Format

> 현행 계약 검토: 2026-11-04. Floor 좌우 표시는 Main 1·2 / 3·4라인의 중간값을 사용한다. 이번 Floor 수정은 [23/23 집중 검증](../../Logs/FloorMidpoint/20261104/after-results-r2.xml), Knob 시작·종료 easing은 [172/172 검증](../../Logs/KnobTiltEase/20261104/results-r1.xml)을 따른다. 기존 통합·독립 빌드 이력은 [TASKS.md](TASKS.md)에 둔다. 이번 변경 후 독립 Player 빌드와 원본 화면 수동 검수는 실행하지 않았다.
> 제작 원본: 일반 `.rd`는 `formatVersion: 1`, Knob 또는 유한 Camera가 있으면 `3`. 기존 `2`는 읽기 호환한다.
> Runtime Package: 일반 채보는 `Version: 1`, Knob 경로 또는 유한 Camera는 `3`. 기존 `1/2`도 공용 정규화를 거쳐 읽는다.

현행 형식은 18~20절에 모았다. 기존 문서의 절 번호를 유지하며, 1~17절의 초기
설계 초안은 문서 끝의 부록으로 이동했다. 부록의 JSON은 현행 파일 예제로 사용하지 않는다.

곡 공통 정보·오디오·재킷 경로는 [MusicContent.md](MusicContent.md), 시간·입력·판정의
실행 의미는 [RhythmSystem.md](RhythmSystem.md)를 따른다.

ChartMaker에서 **Preview**는 왼쪽 노트 배치·편집 화면이고, **In-Game**은 오른쪽
게임 표시 화면이다. **In-Game Test Play**는 오른쪽 화면에서 채보와 음악을 재생해
확인하는 자동 재생이다. `Playback → Open Manual Test Play`는 ChartMaker를 닫고 미저장
채보와 현재 음원, 시작 보정으로 Test Play 단독 씬을 실행한다. 돌아오면 채보·Undo/Redo·
선택·저장 상태·스크롤과 확대율을 복원한다. 기본 키는
`Z X C V`(Main), `M , . /`(Air), 좌우 Shift(왼쪽·오른쪽 Scratch)다. 곡과 마지막
판정이 끝나면 Restart 또는 Back to ChartMaker를 선택할 수 있고, Esc로 바로 복귀한다.
`Notes/Chart Maker`의 `_CM` 프리팹은 Preview에 쓰고, `Notes/Ingame`의
`_IG` 프리팹은 In-Game, Manual Test Play, Game에 쓴다.

## 18. ChartMaker Editor JSON 형식 버전 1~3

ChartMaker의 기본 저장 형식은 UTF-8 JSON이며 전용 확장자는 `.rd`이다. 편집 원본은
`measure`와 `position`을 유지하고, 테스트 플레이와 Gameplay에 전달하기 전에 공용
`ChartCompiler`가 `ChartTime`과 `FloorPosition`을 계산한다. 반복되는 채보 본문은
기존 Native TXT 한 줄을 그대로 JSON 문자열 배열에 담아 간결하게 유지한다.

```json
{
  "format": "REmindChart",
  "formatVersion": 1,
  "musicId": "demo_song",
  "level": 11,
  "author": "Unknown",
  "gimmickId": "",
  "baseBpm": 120.0,
  "musicStartCorrectionMs": 0.0,
  "revision": "example_revision",
  "notes": [
    "000|0000|LF------|--------|00000000|-1|-|F|-",
    "000|1200|--------|----NT16|00010000|240|0.5|T|N:-5*"
  ],
  "eventDictionary": [
    {
      "position": 1200,
      "effectId": "fx_example",
      "effectTypeId": "camera.offset",
      "commandId": "",
      "order": 0,
      "parameters": {
        "durationMs": 400,
        "offsetX": 0,
        "offsetY": 0,
        "rollDegrees": 0
      }
    }
  ]
}
```

현재 최상위 필드는 다음과 같다. 이 표는 저장 계약이며 아래 부록의 초기 DTO와
다르다. 버전 1 파서는 허용하지 않은 최상위 필드를 거부한다.

| 필드 | 현재 의미 |
| --- | --- |
| `format`, `formatVersion` | `REmindChart`, 정수 `1` |
| `musicId` | 소속 곡 ID. 난이도 ID는 `.rd` 파일명에서 결정 |
| `level`, `author` | 채보별 숫자 레벨과 제작자. 테스트 채보의 `level: 0`은 미정 표시 |
| `extraName` | `Extra.rd`에서만 쓰는 필수 표시명. 기록 ID는 항상 `extra` |
| `jacketFile` | 선택적 난이도 재킷 파일명. 경로 규칙은 [MusicContent.md](MusicContent.md) |
| `gimmickId` | 곡별 C# MusicGimmick 등록 ID, 없으면 빈 문자열 |
| `baseBpm` | 0보다 큰 유한한 시작 BPM |
| `musicStartCorrectionMs` | 유한한 밀리초 보정값. 부호는 [RhythmSystem.md](RhythmSystem.md)의 보정값 계약 참조 |
| `revision` | 저장된 편집 문서 식별값 |
| `notes` | 위치순 행 문자열 배열. 노트가 없어도 배열 자체는 필요 |
| `eventDictionary` | Effect 정의와 파라미터 배열. Effect가 없으면 빈 배열 |
| `extraNotes` | 선택. 점수에 들지 않는 추가 노트를 그룹별로 담는다(18.4절). 그룹이 없으면 필드를 쓰지 않는다 |

새 `.rd`에는 `difficultyId`를 기록하지 않는다. 기존 파일의 `difficultyId`는
이행을 위해 읽을 수 있지만, 곡 폴더에서는 파일명과 다른 값을 거부한다.

곡 제목·아티스트·오디오 경로는 [MusicContent.md](MusicContent.md)의 SongData 에셋에서
관리한다. 현재 `.rd`는 노트마다 정수 `timeMs`를 저장하지 않는다.
공용 컴파일 결과의 시간은 `double` 밀리초다.

ChartMaker의 **Open Chart (`Ctrl+O`)**는 `.rd`를 열어 노트와 채보 설정을 불러온다.
편집 중인 채보에 미저장 변경이 있으면 먼저 저장 여부를 확인한다. 채보를 수동으로
열 때 현재 음원과 볼륨은 유지된다.

**Open Music (`Ctrl+Shift+O`)**은 WAV, MP3, OGG, AIF, AIFF 중 선택한 음원만
바꾼다. 앱 시작 시에는 최근 채보를 복원한 뒤 곡 데이터에 연결된 음원을 우선 복원하고,
그 음원을 사용할 수 없으면 최근 음원을 복원한다.

- 각 `notes` 문자열의 열은
  `measure|position|main notes|scratch notes|air notes|target BPM|line speed|effect|camera`
  순서다. 이름은 `notes`지만 BPM·속도·Effect·Camera 행도 함께 담는다.
- 행은 `(measure, position)` 오름차순이며 같은 위치를 중복할 수 없다.
- `position`은 한 마디 안의 `0000`~`4799` 정수다.
- Main Note의 line은 `1`~`4`, hand는 `L` 또는 `R`이다.
- Tap의 `point`는 `Tap`, Long Tap은 `Start`와 `End`를 순서대로 사용한다.
- 일반 Tap과 Long Tap에는 Powered 속성이 없다.
- Scratch side는 `Left` 또는 `Right`다. 단 Scratch는 `Tap`, Long Scratch는
  `Start`, 0개 이상의 `Mid`, `End` 순서로 닫힌다.
- Scratch motion은 `N`(None), `G`(Gradual), `I`(Instant), `R`(Release),
  amount는 `00`~`99`다. `R`은 Long Scratch의 `Mid`와 `End`에만 사용할 수 있다.
- Air Note는 Main 1~4에 대응하며 값은 `00`~`99`다.
- Air의 `00`은 노트 없음이며 실제 노트 값은 `1`~`99`다. IG Body 로컬 Z는
  `-0.75 - 8 × (Value / 99)`다. 0은 표시 기준 -0.75, 99는 -8.75이며,
  CM·hand CM·배치 미리보기는 프리팹 Body Z를 유지한다. 노트 루트의 레인·시각·Z
  오프셋과 Shadow·비활성 guide line은 변경하지 않는다.
- 변경 없는 BPM은 `-1`, Line Speed와 Camera는 `-`, Effect는 `F`로 쓴다.
- Camera는 `spin:offsetX`이며 spin은 `L`, `N`, `R` 중 하나다.
- Marker가 있는 행은 별도 열을 추가하지 않고 Camera 열 뒤, 즉 문자열 마지막에
  `*`를 하나 붙인다. Marker는 판정·스크롤·카메라에 영향을 주지 않는 위치 표식이다.

행 문자열의 실제 토큰은 다음과 같다. 위의 `line`, `hand`, `point`는 의미를
설명하는 명칭이며 버전 1의 개별 JSON 프로퍼티가 아니다.

| 열 | 고정 길이와 인코딩 |
| --- | --- |
| Main | 8문자: Main 1~4 순서의 2문자 토큰. `--` 또는 손 `L/R` + `F`(Tap), `S`(Start), `E`(End) |
| Scratch | 8문자: Left, Right 순서의 4문자 토큰. `----` 또는 motion `N/G/I/R` + 지점 `T/S/M/E` + 두 자리 amount |
| Air | 8문자: Main 1~4 순서의 두 자리 값. `00`은 없음 |

예제의 `NT16`은 오른쪽 단일 Scratch다. `NS16`으로 쓰면 닫는 End가 필요한
Long Scratch Start를 뜻한다.

형식 버전 1은 실행 가능한 Effect의 정체성과 파라미터를 행 문자열과 분리해
`eventDictionary`에 저장한다. 곡·난이도·타이밍 정보 뒤에 긴 `notes`와
`eventDictionary` 배열을 둔다. `eventDictionary`는 현재 Effect 정의만 담는 배열이다.

- `musicId`: 채보가 속한 곡의 ID. 난이도 ID는 파일명에서 결정한다.
- `gimmickId`: `music.call`이 사용할 곡별 C# MusicGimmick 등록 ID. 없으면 빈 문자열이다.
- `revision`: 저장된 편집 문서의 식별값이다.
- `eventDictionary`: Effect가 `T`인 각 행과 정확히 하나씩 대응한다.
- `position`: `measure * 4800 + position`으로 계산한 절대 chart position이다.
- `effectId`: 문서 안에서 고유한 stable ID다.
- `effectTypeId`: 등록된 공용 Effect 종류다. `music.call`은 곡 기믹 명령 호출을 뜻한다.
- `commandId`: 일반 Effect는 빈 문자열, `music.call`은 등록된 명령 ID다.
- `order`: 같은 시각 Effect끼리의 0 이상 실행 순서이며 같은 시각에는 고유해야 한다.
- `parameters`: 해당 Effect의 조정값 객체다. 설정이 없는 명령은 생략할 수 있다.

Effect를 이동·정렬할 때 `effectId`를 유지하고, 복사할 때는 새 ID를 만든다. v7의
의미가 지정되지 않은 Effect는 로드 시 ID만 만들어 보존하며 종류를 추정하지 않는다.
종류가 지정되기 전까지 편집/재저장은 가능하지만 컴파일과 재생 준비는 실패한다.

Line Speed는 표시 이동량만 변경하고 판정 시각은 바꾸지 않는다. 예를 들어
행의 Line Speed 열 값 `0.5`는 그 지점부터 같은 BPM의 기본 표시 이동량을 절반으로 만든다.

Camera Note가 처리되는 순간의 기준값은 다음과 같다.

```text
CameraReferenceX = LineCenterXAtEvent + OffsetX
SpinDurationMs = 175 * 120 / EventBpm
```

`Left`는 반시계 `+360도`, `Right`는 시계 `-360도`, `None`은 회전 없음이다.
회전 진행은 EaseInOut으로 평가하며 BPM 120에서는 175ms, BPM 240에서는
87.5ms가 걸린다.

In-Game 카메라는 스크롤과 In-Game Test Play 모두에서 회전 방향의 반대쪽으로 X를
함께 보정한다. 360도 Spin은 시작과 끝에서 `0`, 회전 중간에서 최대 `3.5`만큼
이동한다. Camera Note가 정한 기준 X의 기울기는 현재 각도에 비례하여 최대 `2`만큼
이동한다. In-Game 카메라는 Line 중심을 추적하며, Powered Scratch의 X는 Line 추적
계산 이후 독립 변수로 최대 `7.5`만큼 추가 적용한다. 오른쪽 `-10도` 롤은 카메라 `-7.5 X`, 왼쪽
`+10도` 롤은 카메라 `+7.5 X`가 된다. Powered 롤에 비례한 Y 회전도 추가하여
`Z +10도`에서는 `Y -2.5도`, `Z -10도`에서는 `Y +2.5도`를 적용한다.
Z 롤이 복귀하면 X 이동도 같은 곡선으로 `0`에 복귀한다.

Scratch 이동 거리는 Amount `10`당 `7.5 horizontal units`, 즉 Amount `1`당
`0.75`다. Long Scratch의 `End`는 `None` 또는 `Release`를 사용할 수 있다. End까지
이어지는 이동은 앞선 `Start` 또는 `Mid`의 Motion을 사용하고, End가 `Release`라면
End부터 별도의 역방향 이동을 시작한다.

`Instant` Scratch는 저장 타입과 판정 시각은 그대로 유지하되 화면 경로를 노트
위치부터 `1/32마디` 동안 선형 보간한다. 현재 좌표계에서는 `150 position units`에
해당하며, Line Speed가 적용된 In-Game에서는 같은 두 ChartPosition의
FloorPosition 구간을 사용한다.

`Release`는 `Instant`와 같은 `1/32마디` 선형 보간을 사용하되, 지정한 Amount만큼
반대 방향으로 이동한다. Long Scratch의 `Mid`와 `End`에만 저장할 수 있다.

Instant Scratch가 처리되면 카메라는 이동 방향의 반대쪽으로 최대 `10도` 기울었다가
원래 자세로 돌아온다. 전체 지속시간은 `200 * 120 / EventBpm` 밀리초다. 처음 10%의
시간에 EaseOut으로 빠르게 최대 각도에 도달하고, 남은 90% 동안 감쇠하며 복귀한다.
BPM 120에서는 약 20ms에 최대 각도에 도달하고 180ms 동안 돌아온다. 좌우 Instant
Scratch가 동시에 처리되면 서로 상쇄하고, 겹친 연출의 최종 기울기는
`-10도`~`10도`로 제한한다. 이 연출은 표시 전용이므로 판정 시각에는 영향을 주지 않는다.
`Release`는 같은 지속시간과 곡선을 사용하며 기울기 방향만 `Instant`의 반대로 적용한다.

Long Scratch의 `Gradual`이 시작되면 BPM과 관계없이 고정 `100ms` 동안 Linear로
이동 방향의 반대쪽 `5도`까지 기울고, 해당 구간이 끝날 때까지 각도를 유지한다.
다음 `Mid`의 Motion이 다시 `Gradual`이면 Attack을 재시작하지 않고 그대로 유지한다.
`Instant`이면 그 위치부터 Instant 충격 곡선을 사용하며, `None`이면 해제를 시작한다.
Long Scratch의 `Mid` 또는 `End`에서 `Release`를 만나면 유지 중인 Gradual 기울기를
고정 `20ms` 동안 원래 각도로 복귀시키는 동시에 역방향 Instant 충격 곡선을 적용한다.
End의 `None`은 Gradual 기울기만 해제한다. Gradual의 Attack과 해제도 표시 전용이며
판정에는 영향을 주지 않는다.

에디터에서 Tap 계열 노트를 선택하고 `Tab`을 누르면 Left/Right Hand가 전환되고,
`Shift+Tab`을 누르면 Tap/Long Tap이 전환된다.
Scratch 계열 노트를 선택한 경우 `Tab`은 Powered를 전환하고, `Shift+Tab`은
Scratch/Long Scratch를 전환한다. Powered를 켤 때 일반 Scratch는 `Instant`, Long
Scratch의 Start/Mid는 `Gradual`, End는 `Release`를 기본값으로 사용한다.

노트 배치 도구 단축키는 `Q` Tap, `W` Scratch, `E` Eraser, `R` Air,
`T` Specials다. Tap 또는 Scratch 도구가 활성화된 상태에서 같은 단축키를 다시
누르면 일반형과 Long형을 전환한다. Specials는 `Speed`, `Effect`, `Camera`,
`Marker` 순서로 순환한다.

`View Page`는 편집 중 입력한 숫자를 유지하며, 확정하면 해당 마디로 이동한다.
Esc로 취소하거나 빈 값을 확정하면 현재 스크롤의 페이지 번호를 다시 표시한다.
노트 입력 영역에서 빨간 판정선 아래를 클릭하면 X 레인은 그대로 선택하고,
Y는 현재 스크롤 위치의 판정선에 맞춘다. 채보 시작보다 앞인 위치는 0으로 제한한다.

Speed 이벤트를 배치하면 기본 배율은 `1`이며, 선택한 뒤 편집 창에서 양수 배율과
위치를 수정할 수 있다. Line Speed는 노트 판정 시각에는 영향을 주지 않는다.

같은 Main 라인에 닫히지 않은 Long Tap 시작점이 있으면 일반 Tap 도구로 배치한
다음 Tap도 그 Long Tap의 End로 처리한다. 편집 입력만 Tap 도구를 공유하며 저장
데이터는 기존과 동일하게 `LongTap End`이므로 파일 형식과 컴파일 규칙은 바뀌지 않는다.
마찬가지로 같은 Scratch 라인에 닫히지 않은 Long Scratch가 있으면 일반 Scratch
도구로 배치한 다음 Scratch를 `LongScratch End`로 처리한다.

Long Tap과 Long Scratch 프리팹은 일반 노트와 구분할 수 있도록 짧은 반투명 Ribbon
Stub을 포함한다. 배치 미리보기와 아직 닫히지 않은 Start/Mid에서만 Stub을 표시하며,
구간이 닫히면 시작점의 Stub은 실제 Ribbon으로 교체하고 End에서는 숨긴다.
일반 Long Tap은 닫힌 구간 전체를 하나의 입체 Box로 표시하며 Start/End의 별도 Cap은
렌더하지 않는다. Game과 Maker 양쪽 몸체는 Tap의 Box 재질, 폭 6과 두께 0.1을 사용하고
Knob 경로를 따라 휘며 앞뒤·아래면도 닫는다. 편집용 시작·끝 Collider와 선택·드래그 동작은 유지한다.
Floor Long은 같은 Box 생성기를 사용하며 `FloorLong_IG`는 폭 20.5,
`FloorLong_CM`은 폭 15와 두께 0.1을 사용한다. 기존 Floor 재질을 공유하고
Start/Mid/End 전체를 한 몸체로 표시한다. 저장과 판정은 기존 `LongScratch` 그대로다.

저장 시 닫히지 않은 Long Note는 저장을 실패시키지 않고 자동 정규화한다.

- 짝이 없는 Long Tap은 일반 Tap으로 변환한다.
- End가 없는 Long Scratch의 Start/Mid는 각각 일반 Scratch Tap으로 변환한다.
- Start가 없는 Long Scratch Mid/End도 일반 Scratch Tap으로 변환한다.
- 정상적으로 닫힌 Long Tap과 Long Scratch는 변경하지 않는다.

저장 성공 후 에디터의 데이터와 표시 오브젝트에도 같은 변환을 적용하므로 바로
Test Play를 시작해도 저장 파일과 동일한 결과를 사용한다.

### 18.1 이전 형식 읽기 호환

ChartMaker의 파일 열기와 최근 파일 복원은 `.rd` 확장자만 허용한다. `.json`과 `.txt`는
선택창에 표시하지 않으며 경로가 직접 전달되어도 로드 전에 차단한다. ChartMaker는
`REmindChart` JSON 형식 버전 1~3만 읽는다. compact JSON v8(별도
`effect.{musicId}.{difficultyId}.json` 짝 파일)/v7, JSON 객체형 v6, 구버전 병렬 배열,
Native 텍스트 파일 리더는 2026-12-08~09에 삭제했다. 아래 Native 행 형식은 v1 `notes`
행과 내부 검증에서 계속 쓰인다.

```text
#REmindChart|6
#BPM|120
#MUSIC_START_CORRECTION_MS|0
measure|position|main notes|scratch notes|air notes|target BPM|line speed|effect|camera
```

> 아래 Native·TempChartData 변환은 삭제된 리더의 과거 동작이다. JSON `.rd` v1~3의 버전 번호와 구분한다.

구버전 Powered Tap `T`는 일반 Tap으로 정규화한다. v1~v5 Camera `T`는
`spin: None`, `offsetX: 0`으로 변환한다. v1~v4 파일에는 Line Speed 이벤트가
없는 것으로 처리하여 기본 배율 `1`을 사용한다.

### 18.2 좌표 호환성

현행 `.rd`의 편집 좌표는 다음 규칙을 사용한다.

- 한 마디의 리듬 기준은 `240 pulses`다.
- 한 pulse는 저장 정밀도 `20 position units`를 가진다.
- 따라서 한 마디는 `4800 position units`이며 유효한 마디 내부 위치는 `0`~`4799`다.
- 화면상의 한 마디 높이는 이전과 동일한 `160 world units`다.
- 좌표 변환은 `30 position units = 1 world unit`이다.
- 3분할은 `1600`, 5분할은 `960`, 16분할은 `300` position units 간격이므로 모두 정수 좌표다.

이전 Native 리더는 v1·v2와 헤더가 없는 파일을 `1600 units/measure`로 해석한 뒤
로드 시 정확히 3배하여 현재 좌표로 변환한다. v3 파일은 위치 좌표를 그대로 읽고,
별도 Scratch motion 필드를 v4 토큰으로 합친다. 레거시 이동 거리는 `00`~`99`로
정규화하며, powered가 아니었던 Scratch는 이동량을 보존한 `N` motion으로 변환한다.
이전 정수 좌표는 전부 손실 없이 변환되며 화면 위치와 BPM 기반 재생 시각은 변하지 않는다.

레거시 `TempChartData` JSON의 `NotePos`도 1600 단위였다. 현재 파일 열기는 이 형식을 지원하지 않는다.

### 18.3 좌우 Floor, Knob 경로와 Camera 범위

Floor/Floor Long은 기존 `Scratch/LongScratch`, 레인 `8/9`를 사용한다. 새 Floor 버튼도
좌우 배치를 사용하며 레인 키와 롱 End의 release 규칙을 바꾸지 않는다.
Floor의 왼쪽 표시 X는 Main 1·2라인의 중간, 오른쪽은 Main 3·4라인의 중간이다.
`NoteFieldLayout`이 실제 Main 좌표의 평균으로 계산한다. Game과 In-Game의 Main 1~4는
-15/-5/5/15이므로 Floor는 -10/+10이다. Preview는 Main -11.25/-3.75/3.75/11.25의
중간인 -7.5/+7.5를 유지한다. 외곽 ±20은 전체 필드 경계이며 Floor 위치가 아니다.
Knob 이동 중에는 같은 Y의 라인 중심 이동량을 이 중간 좌표에 한 번 더한다. Tap, Long의
시작·끝 표시와 리본은 같은 기준을 사용한다. Step 정각은 기존대로 Step 후 위치를 사용한다. 기존 중앙
`CenterTap/CenterHold`는 왼쪽으로 이행한다. 같은 왼쪽 지점 충돌이나 롱 중첩은 공용
`ChartLegacyMigration.Normalize`가 오류를 반환한다. 입력 원본을 덮어쓰거나 합치지 않는다.

Maker 텍스트 codec은 이전부터 같은 좌측 롱 내부의 단타를 거부한다. Core가 해당 조합을
허용하더라도 이행한 복제본을 Maker codec으로 검증하고 `FLOOR_MIGRATION_LEFT_SEQUENCE`
오류를 반환한다. 이 경우 입력 `.rd`와 열려 있는 문서를 보존한다. Core에 새 금지 규칙을
추가한 것은 아니다. 사용자 편집으로 충돌을 해결한 뒤 저장한다.

Knob는 판정 노트가 아닌 `ChartDocument.KnobPaths`의 선과 카메라 경로다. Snapshot의
`KnobPaths/KnobPathMap`으로 평가하며 점수·콤보·체력·판정 타깃이나 입력 소비에 포함하지 않는다.
경로가 있는 채보는 첫 Start 전에도 Powered 누적 이동을 섞지 않고 중심 X=0을 사용한다.
Start를 포함한 모든 점은 저장 X(-1~1)를 자유롭게 편집한다. 배치·드래그·방향키·팝업은
입력한 저장 X를 그대로 사용하며, 팝업 표시 단위는 -2.5~2.5다.
실제 X는 `직전 경로 끝 X + 현재 저장 X - 해당 경로의 첫 저장 X`다. 예를 들어 실제 끝이 3이고
다음 경로의 저장점이 2→4라면 실제 3→5로 이어진다. 이 예시는 상대 이동의 설명이며 저장 X 범위를
확장하지 않는다. 공백과 마지막 종료 후에도 끝 위치를 유지하며 누적 실행 X는 clamp하지 않는다.
Preview의 선·아이콘은 저장 X를, Game과 In-Game의 라인과 카메라는 누적 `XNormalized × 20`을
사용한다. 임의 위치 이동·역방향 스크롤·재시작은 프레임 이력 없이 같은 chart time으로 평가한다.
Camera가 비활성일 때 카메라도 같은 누적 X를 따르며 `TiltDegrees`를 한 번만 적용한다.
Knob 기울기의 기준 중심 `centerX`는 처음에는 0이며, **각 경로가 끝난 실제 누적 라인 X**로 갱신한다.
진행 중 구동 거리는 `actualX - centerX`이며 카메라의 추적 이동과 별개다. 구동 목표는
`-10° × clamp(actualX - centerX, -1, 1)`이며 현재 중심에서 월드 ±20만큼 떨어지면 평형 roll은 ∓10°다.
그보다 멀어지면 힘은 포화되며, 실제 누적 라인의 위치는 계속 이동할 수 있다.
운동식은 `roll'' + 8 roll' + 16 roll = 16 target`이다. 초 단위를 사용하며 복원 계수는
16/s², 감쇠 계수는 8/s다. 갑작스러운 최대 입력은 약 0.42초에 평형 각도의 50%,
0.97초에 90%에 도달한다. 고정 attack/return 시간 대신 현재 각도와 각속도가 이어진다.
중앙으로 복귀하면 남은 각속도가 감쇠하고, 일정한 라인 위치에서는 유한한 평형 각도로 수렴한다.
경로 종료 시 라인·카메라의 누적 X는 유지하며 그 위치가 새 중심이 된다. 구동 거리가 0이 되어
기존 각도·각속도를 이어받아 중립으로 감쇠한다. 내부 Middle·Step은 기준 중심을 바꾸지 않는다.
종료와 다음 Start가 같은 시각이면 이전 종료 중심을 갱신한 뒤 다음 경로와 Step을 적용한다.
마지막 Step과 길이 0 경로도 종료점에서 중심을 확정하며 시간 길이 0의 힘 충격은 추가하지 않는다.
임의 시각·역순 조회·재시작은 동일한 상태를 낸다. yaw는 roll의 -0.25배다.
Camera 구간 `[start,end)`이 우선하고, 그동안에도 Knob 상태는 채보 시각에 따라 진행한다.
Camera가 끝나면 해당 시각의 Knob 각도로 돌아온다. Game, In-Game 자동·Manual Test Play는
이 공용 계산을 사용한다. 일반 Scratch의 선형 attack·20ms release와 BPM 비례 impulse는
기존 규칙을 따른다.

Maker Knob 노드는 Start/Middle 두 종류다. `Tab`은 outgoing Linear → Sin → Cos를,
`Shift+Tab`은 Start ↔ Middle을 순환한다. Sin/Cos는 ¼주기 연결이다. Middle은 앞선 Start에
속한 노드가 없으면 아이콘만 표시한다. 같은 줄의 두 번째 노드는 Second Point이며
First→Second를 가로 Step으로 연결한다. 별도 Knob End 배치/이동 cursor는 제공하지 않는다.

새 `.rd` v3의 `centerNotes`에는 Knob 노드만 쓴다. 각 행은 `position`,
`kind`(`knobStart/knobMiddle`), `x`(-1~1), `curve`(`linear/sin/cos`),
`interpolation`(`linear/step`)과 선택적 `second: true`를 가진다. 기존 v2 중앙 Floor는
읽을 때 좌측 행으로 이행하며 새 저장에 중앙 Floor 행을 남기지 않는다.
공용 경로는 incoming 보간값을 사용하므로 Maker의 앞 노드 outgoing curve를 다음 점에 투영한다.

왼쪽 Preview에는 편집 핸들과 배치 경로를 표시한다. 오른쪽 In-Game과 Game에는 완성된 Knob 리본만
표시한다. 리본은 Notes 레이어에서 다른 노트보다 아래이며 X는 경로의 누적 위치를 사용한다.
리본과 레인의 표시 Y는 `ScrollMap.FloorPositionAtChartPosition(position) × 재생 배속`이다.
노트·라인·카메라는 같은 채보의 Knob 경로를 따라 이동한다.
Preview의 X 범위는 ±15, Game과 In-Game은 ±20이다. Preview 줌과 In-Game 배속은 따로 조절한다.

Camera는 첫 클릭으로 Start, 이후 위치 클릭으로 End를 배치한다. End 표시를 드래그하거나
편집 팝업의 End measure/position을 수정할 수 있다. 기존 Offset X와 L/N/R Spin 편집도 유지한다.
저장 전에 종료점을 완성해야 한다. 새 v3의 `cameraRanges`는 기존 Camera 행과 1:1 대응하며
`position`, `endPosition`, `legacy`를 저장한다. legacy만 End=-1을 허용한다.

새 Camera의 활성 범위는 `[Start, End)`이다. 활성 중에는 Start 시점 라인 중심 + Offset X를
카메라 기준으로 사용하고 Camera 회전만 적용한다. Knob 라인은 계속 진행하지만 Knob/Powered의
기울기·kick은 카메라에 중복 적용하지 않는다. End 정확 시각부터 현재 시각의 Knob 상태로 복귀한다.
종료점 없는 기존 Camera는 `IsLegacyReference=true`로 읽고 다음 Camera 갱신까지 지속한다.
유한 Camera끼리의 겹침은 공용 컴파일러가 거부한다.

Knob가 없는 채보의 기존 Powered 경로는 유지한다. 그 뒤 시작한 Camera는 Maker/Game 모두
같은 누적 라인 기준을 사용한다. Instant/Release의 마지막 `150 position` 경계도 Maker의
최대 편집 위치 clamp와 맞춘다. `ChartAuthoringLimits.MeasureCount=1000`을 공유한다.

편집 노드는 `Assets/Prefabs/Notes/Chart Maker/KnobPoint.prefab`의 1:1 비율 Sprite 아이콘이다.
SpriteRenderer의 Sprite는 교체할 수 있으며 원본 이미지의 종횡비를 제한하지 않는다.
Sliced 표시와 클릭 영역은 각각 정사각형으로 유지한다. 현재 프리팹 디자인 설정은 표시 7×7,
클릭 영역 5×5이며 영구 고정 규칙이 아니다. 크기는 프리팹에서 조정할 수 있다. 테스트는
프리팹에 설정된 크기·정사각형 비율·실제 bounds·중심 정렬·세로 배율 보정의 보존을 검증한다.
배치·선택·이동·삭제의
단위는 이 아이콘이고 Knob 경로는 저장된 노드를 연결하는 표시다. 같은 줄에 추가하면
Second Point가 되며, 이후 경로는 Second에서 이어진다. First를 삭제하면 남은 Second의
Start/Middle 종류와 곡선은 유지한다. 아이콘 드래그 중에도 선을 갱신하며 저장 좌표는
이동 확정 시에만 바꾸고 취소 시 복원한다. 시간 이동도 First → Second 순서를 유지한다.

Game과 Maker에는 별도의 이동 커서나 방향 화살표가 없다. `knobPathMaterial`을 지정하면
공용 RibbonMesh가 그 Material을 공유하며 텍스처·색상을 덮어쓰지 않는다. 미지정 시 임시
흰색 경로를 표시하며 코드에서 Tint를 지정하지 않는다. 저장·출력·In-Game Test Play 검사의 범위와
수동 검수는 [TASKS.md](TASKS.md)에 둔다.

### 18.4 추가 노트 그룹 (`extraNotes`)

원래 채보에는 없고 곡 연출에 따라 더 나오는 노트다. `notes`와 섞지 않고 그룹 이름별로
따로 담는다. 그래서 원래 채보의 행 형식, 점수, 만점, 판정 수 계산은 바뀌지 않는다.

```json
"extraNotes": [
  {
    "group": "red",
    "startsHidden": false,
    "notes": [ "000|2400|--LF----|--------|00000000|-1|-|F|-" ]
  },
  { "group": "anomaly", "startsHidden": true, "notes": [] }
]
```

- `group`: 문서 안에서 고유한 이름. 글자·숫자·`_`·`-`만 쓰고 32자 이하다.
- `startsHidden`: `true`면 꺼진 채 시작하고 곡 스크립트가 켤 때까지 플레이에 나오지 않는다.
- `notes`: 원래 채보와 같은 행 형식이다. Main·Scratch·Air 노트만 담을 수 있고,
  BPM·Line Speed·Effect·Camera·Marker·중앙 노트(Floor, Knob)가 있으면 읽기와 저장을 거부한다.
  타이밍은 원래 채보의 BPM을 그대로 따른다.
- 추가 노트의 시작은 원래 채보나 다른 그룹의 노트 시작과 같은 레인·같은 시각에 놓을 수 없다
  (`EXTRA_NOTE_LANE_TIME_COLLISION`). 한 번의 입력이 두 노트에 답할 수 없기 때문이다.
- 노트 ID는 원래 채보와 모든 그룹을 통틀어 고유하다. ChartMaker는 `extra:<그룹>:` 접두사를 붙인다.
- 형식 버전은 올리지 않는다. 이 필드를 모르는 이전 ChartMaker는 허용하지 않은 최상위 필드로
  보고 파일을 거부한다.

컴파일 결과에서는 `PlayableChartSnapshot.ExtraNoteGroups`에 그룹별 노트·판정 타깃·구간으로
들어가며, `Notes`, `JudgementUnitCount`, `JudgementWeightTotal`에는 포함되지 않는다.

Game에서는 원래 노트와 같은 판정 세션에서 시간순으로 같이 판정하되 게이지에만 반영한다.
그룹을 켜고 끄는 것과 집계는 곡 스크립트가 한다([MusicContent.md](MusicContent.md)).

ChartMaker 편집(2026-12-17): Edit 메뉴 아래쪽의 Note group 항목에서 편집할 그룹을 고른다(`Default`는 원래 채보).
`New group`에 이름을 적고 `Add Group`으로 만들고, 그룹을 고른 상태에서 `Delete Group`(실행 취소 불가, 그 그룹의 노트도 지움),
`Hide ... At The Start`(startsHidden)를 쓴다. 새로 찍는 노트는 고른 그룹에 들어간다.
고른 그룹이 아닌 노트는 흐리게 보이고 선택·이동·삭제가 안 되지만 자리는 차지하므로, 같은 레인·같은 위치에는 다른 그룹 노트를 찍을 수 없다.
추가 그룹을 고른 동안에는 Tap·Long·Scratch·Air만 찍을 수 있다.
롱노트의 끝점을 다른 그룹에서 찍으면 그 끝점은 시작점의 그룹으로 들어간다.
편집기 안에서는 모든 그룹의 노트가 같은 행 데이터(`ChartHolder.noteLayers`·`airLayers`)에 있고,
저장할 때 `ChartExtraGroupState.Split`이 `notes`와 `extraNotes`로 나눈다. 열 때는 `Merge`가 합친다.

현재 한계: ChartMaker의 Manual Test Play는 그룹을 Game처럼 따로 다루고 숨김 시작 그룹은 내보내지 않는다(곡 스크립트가 없어 켜지지 않는다). In-Game Test Play와 Preview는 모든 그룹의 노트를 일반 노트처럼 보여 준다
(숨김 시작 그룹도 나오고 점수에도 들어간다). 그룹별 색은 채보가 아니라 SongData에 적는다([MusicContent.md](MusicContent.md)).

## 19. Effect 파라미터

Effect의 조정값은 같은 `.rd`의 `eventDictionary[].parameters` 객체에 둔다.
Effect 행·ID·종류·순서와 함께 검증한 다음 `.rd` 한 파일을 저장한다.
설정이 없는 명령은 `parameters`를 생략할 수 있다. `camera.offset`에서
`attackMs`/`releaseMs`가 없으면 0ms로 읽고, 새 설정은 각각 100ms를 기본으로 쓴다.

Effect별 필드, 범위, ChartMaker 작업 순서, 실행·정리·In-Game Test Play 제한은
[EffectGimmickGuide.md](EffectGimmickGuide.md)를 따른다.

## 20. Game 전달용 Runtime Package

`.rd`는 ChartMaker의 제작 원본이며, Game은 내보낸 `.rmp.json`을 사용한다.
`ChartMakerRuntimePackageExporter`가 편집 데이터에서 공용 `ChartDocument`를
구성하고 `RuntimeChartPackageCodec.Export`로 컴파일·직렬화한다.

일반 채보는 `Version: 1`, Knob 경로나 유한 Camera를 포함하면 `Version: 3`을 사용한다.
추가 노트 그룹이 있으면 `Version: 4`를 쓰고 선택 필드 `ExtraGroups`(`Name`, `StartsHidden`,
`Notes`)에 담는다. 그룹이 없는 채보의 버전은 그대로다.
`.rd` 버전과 별개이며 `MusicId`, `DifficultyId`, `ChartOffsetMs`, `Notes`, `Effects`,
`Parameters`, `KnobPaths` 등 PascalCase 필드를 사용한다. Knob는 `Notes`나 판정 타깃에
넣지 않는다. Camera는 선택적 `EndPosition/IsLegacyReference`로 범위를 보존한다.
Air 노트는 선택적 `AirValue`로 원본의 1~99 값을 보존한다. 필드가 없는 기존 패키지는
기존 제작 기본값 1을 사용한다. `.rd` 원래 Value를 Game에 전달하려면 패키지를 다시
내보내야 하며 기존 `.rmp.json`을 일괄 재작성하지 않는다. 패키지 버전은 유지한다.
기존 v1/v2의 중앙 Floor·판정 Knob는 Import 후 공용 정규화로 좌측 노트·경로로 옮긴다.
좌측과 충돌하면 원본을 유지하고 오류를 반환한다. 기존 v1 파일을 일괄 재작성하지 않는다.

Game의 `GameplayChartPreparation`은 Package를 Import할 때 공용 문서를 복원하고
다시 컴파일한다. 이후 공용 Effect 파라미터와 실행 준비를 검증하여
`PreparedGameplayChart`를 만든다. 저장된 계산 결과를 검증 없이 신뢰하지 않는다.
원본 수정 후에는 Package를 다시 내보내며, 두 파일을 독립적인 편집 원본으로 관리하지 않는다.

파서·컴파일러·재생 준비는 서로 다른 검증 경계다. 파일을 열거나 저장할 수 있다는
사실만으로 실행 가능한 채보임을 보장하지 않는다. 전체 흐름과 책임은
[GameplayStructure.md](GameplayStructure.md), 현재 수동 검수는 [TASKS.md](TASKS.md)를 따른다.

## 부록: 이전 설계 초안 (1~17절)

아래는 초기 데모 설계 기록이다. semver 문자열 버전, 정수 `timeMs`, 메타데이터
중복 소유, Air 레인의 Hold 예제 및 별도 `timing` 객체는 현행 `.rd` 계약이 아니다.
“미정 사항”도 당시 상태이며 현재 제품 결정은 [ROADMAP.md](ROADMAP.md)에서 관리한다.
호환 파서가 이 초안 전체를 지원한다고 해석하지 않는다.

## 1. 기본 원칙

- 파일 형식은 UTF-8 JSON이다.
- 최상위 `formatVersion`을 반드시 포함한다.
- 레인은 `0`~`9`다. `0~3`은 Ground Main 1~4, `4~7`은 AirMain 1~4,
  `8~9`는 Ground Left/Right다.
- AirMain에는 단일 판정 노트만 저장하며 공중 Long Note는 지원하지 않는다.
- 노트의 기준 시간은 정수 밀리초 `timeMs`다.
- `timeMs = 0`은 오디오 파일의 샘플 0이다.
- BPM, beat, tick은 에디터 표시와 재편집 및 화면 스크롤 계산에 사용한다.
- Line Speed는 화면 스크롤에만 사용하며 판정 시각을 변경하지 않는다.
- 런타임 판정은 최종 `timeMs`를 사용한다.
- 실제 키 바인딩은 채보에 저장하지 않는다.

## 2. 파일 예시

```json
{
  "formatVersion": "0.1.0",
  "chartId": "demo-song-normal",
  "songId": "demo-song",
  "title": "Demo Song",
  "artist": "Unknown",
  "charter": "S-Series",
  "difficulty": {
    "id": "normal",
    "name": "Normal",
    "level": 5
  },
  "laneCount": 10,
  "audioFile": "demo-song.ogg",
  "chartOffsetMs": 0,
  "preview": {
    "startMs": 30000,
    "durationMs": 15000
  },
  "timing": {
    "baseBpm": 120.0,
    "bpmChanges": [
      {
        "timeMs": 0,
        "bpm": 120.0
      }
    ],
    "lineSpeedChanges": [
      {
        "timeMs": 0,
        "multiplier": 1.0
      }
    ],
    "timeSignatures": [
      {
        "timeMs": 0,
        "numerator": 4,
        "denominator": 4
      }
    ]
  },
  "notes": [
    {
      "id": "n000001",
      "type": "tap",
      "lane": 0,
      "timeMs": 1000
    },
    {
      "id": "n000002",
      "type": "tap",
      "lane": 9,
      "timeMs": 1000
    },
    {
      "id": "n000003",
      "type": "hold",
      "lane": 4,
      "timeMs": 2000,
      "durationMs": 1000
    }
  ]
}
```

## 3. 최상위 필드

| 필드 | 타입 | 필수 | 의미 |
|---|---|:---:|---|
| `formatVersion` | string | O | 채보 형식 버전. 초기값 `0.1.0` |
| `chartId` | string | O | 채보 고유 ID |
| `songId` | string | O | 곡 고유 ID |
| `title` | string | O | 표시용 곡 제목 |
| `artist` | string | O | 표시용 아티스트 |
| `charter` | string | O | 채보 제작자 |
| `difficulty` | object | O | 난이도 정보 |
| `laneCount` | integer | O | 현재 버전에서는 반드시 `10` |
| `audioFile` | string | O | 채보 파일 기준 상대 오디오 경로 또는 파일명 |
| `chartOffsetMs` | integer | O | 채보 전체 시간 보정값 |
| `preview` | object | X | 곡 미리듣기 구간 |
| `timing` | object | O | BPM과 박자표 메타데이터 |
| `notes` | array | O | 노트 목록 |

## 4. 버전 규칙

`formatVersion`은 `MAJOR.MINOR.PATCH` 문자열을 사용한다.

- `MAJOR`: 기존 런타임이 안전하게 읽을 수 없는 구조 변경
- `MINOR`: 하위 호환 가능한 필드 또는 노트 종류 추가
- `PATCH`: 의미 변경 없는 문서, 검증, 직렬화 수정

초기 정책:

- 런타임은 지원하지 않는 `MAJOR` 버전을 즉시 거부한다.
- 더 높은 `MINOR` 버전은 알 수 없는 필드가 있어도 핵심 필드가 유효하면 경고 후 로드를 시도할 수 있다.
- 필수 필드를 알 수 없거나 지원하지 않는 노트 타입이 있으면 로드를 거부한다.
- 에디터는 저장 시 자신이 지원하는 최신 버전으로 명시적으로 마이그레이션한다.

## 5. ID 규칙

### 5.1 `chartId`

- 저장소 또는 배포 단위에서 고유해야 한다.
- 권장 형식: `{songId}-{difficultyId}`
- 영문 소문자, 숫자, 하이픈 사용을 권장한다.

예시:

```text
demo-song-normal
```

### 5.2 Note `id`

- 채보 파일 내부에서 고유해야 한다.
- 노트 정렬 순서와 관계없이 유지되어야 한다.
- 에디터에서 노트를 이동해도 가능하면 같은 ID를 유지한다.
- 런타임 판정 결과와 디버그 로그는 이 ID를 기준으로 연결한다.

권장 형식:

```text
n000001
n000002
```

## 6. 난이도

```json
{
  "id": "normal",
  "name": "Normal",
  "level": 5
}
```

| 필드 | 타입 | 필수 | 규칙 |
|---|---|:---:|---|
| `id` | string | O | 시스템 식별자 |
| `name` | string | O | 화면 표시 이름 |
| `level` | number | O | 난이도 수치. 최종 범위는 미정 |

## 7. 시간과 오프셋

### 7.1 `timeMs`

- 정수만 허용한다.
- 음수를 허용하지 않는다.
- 오디오 파일의 샘플 0부터 계산한 시각이다.
- Chart Offset을 적용하기 전의 원본 노트 시각이다.

최종 목표 시각:

```text
judgementTargetMs = note.timeMs + chartOffsetMs
```

### 7.2 `chartOffsetMs`

- 정수 밀리초다.
- 양수는 모든 노트 판정을 늦춘다.
- 음수는 모든 노트 판정을 앞당긴다.
- 사용자 장치 보정값은 여기에 포함하지 않는다.

### 7.3 정밀도

- 에디터 내부에서 beat/tick 또는 더 높은 정밀도를 사용해도 된다.
- JSON으로 내보낼 때 가장 가까운 정수 밀리초로 반올림한다.
- 반올림으로 인한 오차는 최대 `0.5ms`다.
- 같은 위치의 노트는 반올림 후 같은 `timeMs`를 가질 수 있다.

## 8. Timing 메타데이터

```json
{
  "baseBpm": 120.0,
  "bpmChanges": [
    {
      "timeMs": 0,
      "bpm": 120.0
    }
  ],
  "timeSignatures": [
    {
      "timeMs": 0,
      "numerator": 4,
      "denominator": 4
    }
  ]
}
```

### 8.1 `baseBpm`

- `0`보다 큰 유한한 숫자여야 한다.
- 첫 BPM 이벤트와 같은 값을 권장한다.

### 8.2 `bpmChanges`

| 필드 | 타입 | 규칙 |
|---|---|---|
| `timeMs` | integer | `0` 이상 |
| `bpm` | number | `0`보다 큰 유한값 |

규칙:

- `timeMs` 오름차순으로 저장한다.
- 같은 `timeMs`에 BPM 이벤트를 두 개 둘 수 없다.
- 첫 이벤트는 `timeMs = 0`이어야 한다.
- BPM 정보가 잘못되어도 이미 저장된 노트 `timeMs`가 자동으로 달라지면 안 된다.

### 8.3 `lineSpeedChanges`

| 필드 | 타입 | 규칙 |
|---|---|---|
| `timeMs` | integer | `0` 이상 |
| `multiplier` | number | `0`보다 큰 유한값 |

- `multiplier = 1`이 기본 표시 속도다.
- Line Speed는 `FloorPosition`만 변경하고 노트 `timeMs`와 판정 윈도우에는
  관여하지 않는다.
- 같은 `timeMs`에 Line Speed 이벤트를 두 개 둘 수 없다.
- 정지(`0`)와 역주행(음수)은 현재 형식에서 허용하지 않는다.

### 8.4 `timeSignatures`

| 필드 | 타입 | 규칙 |
|---|---|---|
| `timeMs` | integer | `0` 이상 |
| `numerator` | integer | `1` 이상 |
| `denominator` | integer | `1`, `2`, `4`, `8`, `16` 중 하나 |

박자표는 에디터 그리드와 마디 표시를 위한 정보다.

## 9. 노트 공통 필드

| 필드 | 타입 | 필수 | 의미 |
|---|---|:---:|---|
| `id` | string | O | 채보 내부 고유 ID |
| `type` | string | O | `tap` 또는 `hold` |
| `lane` | integer | O | `0`~`9` |
| `timeMs` | integer | O | 노트 시작 시각 |

공통 규칙:

- `lane < 0` 또는 `lane >= laneCount`인 노트는 오류다.
- `timeMs < 0`인 노트는 오류다.
- 같은 레인과 같은 시각에 동일 종류 노트를 여러 개 둘 수 없다.
- 서로 다른 레인은 같은 시각을 사용할 수 있다.
- 노트 배열은 `(timeMs, lane, id)` 순으로 저장하는 것을 권장한다.
- 런타임은 파일 순서를 신뢰하지 않고 로드 후 정렬한다.

## 10. Tap

```json
{
  "id": "n000001",
  "type": "tap",
  "lane": 2,
  "timeMs": 1500
}
```

규칙:

- `durationMs`를 가지지 않는다.
- `KeyDown` 이벤트 하나로 판정한다.

## 11. Hold

```json
{
  "id": "n000002",
  "type": "hold",
  "lane": 4,
  "timeMs": 2000,
  "durationMs": 1000
}
```

| 필드 | 타입 | 필수 | 의미 |
|---|---|:---:|---|
| `durationMs` | integer | O | Hold 유지 시간 |

규칙:

- `durationMs > 0`이어야 한다.
- 종료 시각은 다음과 같다.

```text
endTimeMs = timeMs + durationMs
```

- 같은 레인에서 Hold 구간과 다른 노트가 겹치는 배치는 첫 데모에서 금지한다.
- Hold 종료점의 별도 ID는 만들지 않는다.
- Hold 중간 tick은 현재 포맷에 저장하지 않는다.

## 12. Preview

```json
{
  "startMs": 30000,
  "durationMs": 15000
}
```

| 필드 | 타입 | 규칙 |
|---|---|---|
| `startMs` | integer | `0` 이상 |
| `durationMs` | integer | `0`보다 큼 |

- 오디오 길이를 넘어가면 런타임에서 가능한 구간으로 제한하거나 오류를 표시한다.
- 데모에서 곡 선택 미리듣기를 구현하지 않으면 이 필드는 무시할 수 있다.

## 13. 유효성 검사

### 오류: 로드 거부

- JSON 파싱 실패
- 지원하지 않는 `formatVersion`의 Major 버전
- 필수 필드 누락
- `laneCount != 10`
- 중복 `chartId` 또는 노트 ID
- 지원하지 않는 노트 타입
- 레인 범위 초과
- 음수 `timeMs`
- Hold의 `durationMs <= 0`
- 같은 레인에서 금지된 노트 구간 중첩
- 유한하지 않은 BPM 또는 난이도 값

### 경고: 로드 가능

- 노트 배열이 정렬되지 않음
- `baseBpm`과 첫 BPM 이벤트 값이 다름
- 알 수 있지만 무시 가능한 선택 필드 존재
- Preview 구간이 오디오 길이를 벗어남
- 노트가 오디오 길이보다 뒤에 있음

### 자동 수정 가능

에디터에서는 사용자 확인 후 다음 항목을 자동 수정할 수 있다.

- 노트 정렬
- 누락된 노트 ID 생성
- Preview 구간 제한
- `baseBpm`과 첫 BPM 이벤트 동기화

런타임은 원본 파일을 자동으로 덮어쓰지 않는다.

## 14. 직렬화 규칙

- UTF-8, BOM 없음 권장
- 들여쓰기 2칸
- 개행은 저장소 규칙에 맞추되 LF 권장
- 필드 순서는 문서 예시 순서를 권장
- 시간값은 정수로 저장
- BPM과 난이도 수치는 JSON number로 저장
- `null` 대신 선택 필드를 생략하는 것을 권장
- 노트 배열은 `(timeMs, lane, id)` 오름차순

## 15. 런타임 로드 결과

JSON을 직접 판정 시스템에 넘기지 않고 다음 단계로 변환한다.

```text
JSON Text
  -> Chart DTO
  -> Validation
  -> Normalization / Sorting
  -> Immutable RuntimeChart
  -> Judgement System
```

런타임 데이터는 최소한 다음 값을 미리 계산한다.

- 노트 시작 시간 초 단위 `double`
- Hold 종료 시간 초 단위 `double`
- 레인별 노트 배열
- 전체 노트 수
- 판정 가능한 마지막 시각

## 16. 호환성 원칙

- 에디터와 게임은 가능한 한 같은 DTO 또는 Schema 패키지를 공유한다.
- 공유가 어렵다면 동일한 JSON Schema와 테스트 채보 파일을 양쪽 저장소에서 사용한다.
- 에디터에서 저장한 샘플 채보를 게임 CI에서 로드하는 통합 테스트를 둔다.
- 게임에서 읽지 못하는 채보를 에디터가 저장해서는 안 된다.

## 17. 미정 사항

- 곡 메타데이터를 채보 파일과 분리할지 여부
- `audioFile`을 상대 경로, Addressables 키, GUID 중 무엇으로 저장할지
- 난이도 level의 최종 범위
- Hold 중첩 허용 여부
- 추가 노트 타입
- BPM 이벤트의 에디터 내부 tick 표현
- JSON Schema 파일의 위치와 자동 생성 방식
