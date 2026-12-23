# Music Content

> 현행 곡 카탈로그 계약 — 2026-10-04 검토
> 제작 형식은 [ChartFormat.md](ChartFormat.md), 진행 상태는 [TASKS.md](TASKS.md)를 따른다.

곡마다 하나의 `SongData` 에셋(ScriptableObject, `SongDataAsset`)이 그 곡의 공통 정보와
난이도별 레벨의 원본이다(2026-12-15 마스터 결정으로 `data.json`을 대체했다). 제작자·Extra 표시명·
전용 재킷·노트·시간·Effect는 `.rd`가 소유한다. 일반 채보는 v1, Knob 경로나 유한 Camera가 있으면 v3로 저장한다. 기존 v2도 읽는다.
Game은 카탈로그 갱신 때 만든 실행 패키지를 받으며 `.rd`를 직접 읽지 않는다.

**ChartMaker는 작업 중인 `.rd` 파일 하나만 본다.** 곡 폴더의 SongData, 음원, 재킷을 읽거나
저장하지 않는다. 음원은 그 채보와 마지막에 같이 쓴 파일을 다시 열고, 기억이 없으면 마지막에 쓴 파일, 그것도 없으면 고르는 창을 띄운다(`.rd`에 음원 경로는 없다).
채보와 음원의 짝은 이 PC의 ChartMaker 설정(PlayerPrefs)에만 남는다. 다른 채보를 열 때 기억된 음원이 있으면 바꿔 불러오고, 없으면 지금 음원을 그대로 둔다. 채보 옆 폴더는 찾지 않는다.
곡별 음량 배수도 ChartMaker에는 적용하지 않는다. 게임에 넣을 때는 작업자가 `.rd`를 곡 폴더로 옮기고,
`musicId` 일치와 고정 파일명 같은 검사는 카탈로그 갱신(`MusicCatalogBuilder.Rebuild`)이 한다.

Unity Project 창에서 우클릭해 `Remind > Music Folder`를 선택하면
`Assets/Data/Music/<musicId>/`에 새 곡 폴더를 만든다. 곡 ID·제목·아티스트와
난이도를 입력하고 `Create Music Folder`를 누르면 생성한 폴더가 선택된다.
최소 한 난이도를 체크하며 기본 선택은 Hard다. 선택한 난이도의 빈 `.rd`와 `<musicId>.asset`(SongData)이 생성된다.
채보의 기본값은 BPM 120, 시작 보정 0ms, 제작자 `Unknown`, 레벨 0이다.
Extra를 선택하면 표시명을 입력한다. 고급 설정에서는 날짜, 시즌, 미리듣기, 볼륨,
재킷 제작자, 숨김 유형, Puzzle 안내와 구매 여부를 정한다.

음원과 재킷은 선택 사항이다. 지정한 원본 파일은 형식을 유지해 곡 폴더에 복사하며
복사본 재킷은 Sprite로 가져오고 SongData에 연결한다. 생성 상태는 `draft`다.
기존 폴더 또는 동일한 곡 ID가 있으면 생성을 거부한다.
SongData만 따로 만들려면 `Create > REmind > Song Data`를 쓴다. 곡 폴더 바로 아래에 SongData는 하나만 둔다.

SongData는 Inspector에서 고친다. 여러 개를 함께 선택하면 한꺼번에 고칠 수 있다.

| 칸 | 뜻 |
| --- | --- |
| Music Id | 1~80자의 영문·숫자·`_`·`-`. 채보의 `musicId`와 같아야 한다. 저장 데이터가 쓰므로 공개 뒤에는 바꾸지 않는다 |
| Metadata Status | `draft`는 카탈로그에서 제외. 그 밖의 값(예: `test`)은 등록 |
| Audio Clip, Jacket | 음원과 공통 재킷의 에셋 참조. 등록 곡은 둘 다 필요 |
| Music Volume Multiplier | `0`~`2`. 음악 볼륨은 이 값 × 0.5 |
| Preview Start / Duration Ms | 곡 선택 미리듣기. 길이는 0 초과 |
| Hidden Type, Unlock Hint | 숨김 유형과 Puzzle 안내문 |
| Requires Purchase, Price | 상점 구매 필요 여부와 가격 조합(Mode All = 모두 지불, Any = 하나만 지불. 기본 유료 재화 1) |
| Date | 추가한 시각. 게임은 쓰지 않는다 |
| Charts | 폴더의 `.rd`마다 한 줄. 카탈로그 갱신 때 다시 만든다 |

**Charts의 레벨**은 SongData가 원본이다. 난이도마다 두 방식 중 하나를 고른다.

- Number: 정수 자리 1~20과 소수 자리 0~9를 드롭다운으로 고른다. `12`와 `7`이면 "12.7"로 보인다.
  정수 자리의 `-`는 미정이며 화면에 `-`로 나온다. 정수 레벨도 "12.0"처럼 소수 자리까지 보인다.
- Text: 특수 표기용 문자열. 적은 그대로 보인다. 곡 선택의 레벨 필터·정렬에서는 레벨 없음으로 취급한다.

곡 선택의 레벨 필터와 정렬은 정수 자리만 본다. Charts의 제작자·Extra 이름·BPM은 `.rd`에서 읽은 값이라 여기서 고치지 않는다.
`.rd`가 처음 보일 때만 `.rd`의 `level`이 레벨 초기값으로 들어오고, 그 뒤로 Game은 `.rd`의 `level`을 쓰지 않는다.
`.rd`가 폴더에서 사라지면 그 줄(레벨 포함)도 다음 갱신 때 사라진다. `draft` 곡의 Charts는 갱신하지 않는다.

`.rd` 파일을 선택하면 Inspector에서 헤더 값(Music ID, Author, Extra Name, Jacket File, Base BPM,
Music Start Correction)을 고치고 `Save to .rd`로 저장한다. 노트 줄은 바꾸지 않으며 기존 채보 저장 경로를 거쳐
전체 검증과 `.rd.bak`이 유지된다. **Base BPM과 시작 보정은 그 채보의 모든 노트 타이밍을 움직인다.**

```text
Assets/Data/Music/i/
  i.asset             # SongData
  audio.mp3
  art.jpg
  Hard.rd
  rmp/
    Hard.rmp.json       # 카탈로그 갱신 시 생성하는 실행 패키지
```

- `musicId`는 제목이나 폴더 이름과 독립적인 곡 식별자다. 채보의
  `musicId`가 이 값과 일치해야 한다.
- `hiddenType`은 `NotHidden`(일반곡), `Masked`(목록에 존재를 표시하되 재킷·곡명·미리듣기를 가림),
  `Puzzle`(선택 시 퍼즐 조건 안내 팝업), `Invisible`(곡 목록에서 존재를 숨김) 네 문자열이다.
  공용 곡 데이터는 `SongHiddenType`으로 해석한다. 생략하거나 `null`이면 `NotHidden`이며,
  빈 문자열·숫자·다른 이름·잘못된 대소문자는 오류로 처리한다.
  해금된 난이도가 하나도 없는 `Masked`와 `Puzzle`은 제목·아티스트·재킷·미리듣기·난이도 정보·기록을 가린다.
  `Puzzle`의 잠긴 난이도를 직접 선택하면 선택적 `unlockHint` 문자열을 기존 안내 팝업에 표시한다.
  비어 있으면 "해금 조건이 아직 공개되지 않았습니다."를 표시한다. 안내문 자체가 조건을 판정하지는 않는다.
  `Invisible`은 해금 난이도가 없으면 모든 곡 목록과 분류에서 제외한다.
  히든곡은 난이도 하나 이상을 해금하면 곡 정보가 공개되지만, 일반 플레이에는 선택한 난이도의 해금이 필요하다.
- 곡 스크립트(2026-12-17): 곡마다 전용 규칙·발동 조건·연출을 코드로 쓴다. 곡 폴더(채보 옆)에 `SongScript`를 상속한 순수 C# 클래스를 두고
  `[SongScript("곡 ID")]`로 곡과 잇는다(예: `lament_rain/LamentRain.cs`, `designant/Designant.cs`). 기반 클래스는 `Assets/Scripts/Gameplay/SongScript.cs`.
  `Assets/Data/Music/REmind.Gameplay.asmref` 때문에 이 폴더의 `.cs`는 Game 어셈블리에 들어가고 ChartMaker 빌드에는 들어가지 않는다.
  스크립트 객체는 시작(재시작 포함)마다 새로 만들므로 그 판의 상태를 필드에 적어도 된다. 수치는 코드에 쓰고, 프리팹은 SongData의 `Presentation Prefab` 칸으로 받는다.
  쓸 수 있는 것: `OnSongStarted`, `OnJudgement`, `OnSongEnded`, `OnChartEvent`(채보의 `Song script event` Event Note가 이름과 함께 부름), `CreateRuleSession`(곡 전용 규칙. 캐릭터 규칙 뒤에 적용돼 겹치면 곡이 이긴다),
  `ReplacesCharacterRule`(true면 캐릭터 능력 없이 기본 게이지로 시작), `NextMusicId`·`NextFadeOutSeconds`(다음 곡으로 넘어가기. 아래 납치 항목).
  난이도는 `SongPlay.DifficultyId`로 받는다. 스크립트 안에서 난 예외는 로그만 남기고 플레이는 계속된다.
- 판별과 진행(2026-12-17): 조건을 판별하는 `Check(play, key)`와 실제로 하는 일인 `Go(play, key)`를 나눈다.
  언제 부를지는 채보의 Event Note `Song script check`·`Song script go`가 정한다([EffectGimmickGuide.md](EffectGimmickGuide.md)).
  `Go`는 같은 키의 마지막 `Check`가 true였을 때만 불린다.
- 추가 노트 그룹(2026-12-17): 채보의 `extraNotes`([ChartFormat.md](ChartFormat.md) 18.4절)를 곡 스크립트가 다룬다.
  `play.Notes("red")`로 그룹의 전체·성공(`Hit`)·놓침(`Missed`) 노트 수를 읽고, `play.ShowNotes("anomaly")`·`play.HideNotes(...)`로 켜고 끈다.
  추가 노트는 점수·콤보·판정 수·결과창 집계에 들지 않고 게이지에만 반영된다. 이미 시작 시각이 지난 노트는 켜도 나오지 않는다.
  추가 노트의 판정은 `OnJudgement`로 오지 않는다.
  그룹의 색은 SongData의 `Extra Note Looks`에 그룹 이름과 색으로 적는다(예: `red` → 빨강). 적지 않은 그룹은 일반 노트와 같은 모양이다.
  색은 노트의 각 색(윗면·옆면·테두리·롱노트 몸통)의 밝기와 투명도는 그대로 두고 색조만 바꾼다(`NoteTint`).
- 납치(곡 이어 넘어가기, 2026-12-17 판별·진행 구조로 바뀜): 원본 곡 스크립트의 `NextMusicId`가 대상 곡이다.
  스크립트가 `play.GoToSong(대상 곡 ID)`를 부르면 결과 화면 없이 같은 난이도의 대상 곡으로 Game 씬 안에서 바로 넘어간다.
  `Go` 안에서 부르면 채보의 그 진행 지점(`Song script go`)에서 곧바로 넘어가고, `GoToSong(id, atSongEnd: true)`거나 `Go` 밖에서 부르면 곡이 끝까지 재생된 뒤 넘어간다.
  현재 `LamentRain.cs`는 키 `to-designant`의 판별 지점에서 Normal 게이지 70% 이상이면 통과다. 통과하면 진행 `to-designant/anomaly`에서 어노말리(자기 SongData의 `Presentation Prefab`)를 켜고, 진행 `to-designant`에서 전환 화면 없이 바로 designant로 넘어간다(마스터 2026-12-17). 두 진행 지점 사이가 어노말리 지속시간이다.
  그래서 Lament Rain 채보에 Event Note 세 개(`Song script check` `to-designant`, `Song script go` `to-designant/anomaly`, `Song script go` `to-designant`)가 있어야 넘어간다. 없으면 넘어가지 않는다.
  넘어가는 방식은 `GoToSong`의 두 번째 인자다. `SongTransition.Immediate`(기본)는 바로 이어지고, `SongTransition.Screen`은 전환 화면을 거친 뒤 시작한다.
  전환 화면은 곡 선택에서 곡으로 들어갈 때 쓰는 공용 곡 진입 창(`SongIntroOverlay`)이다. 씬은 바꾸지 않고 `SceneTransitionController.CoverInPlace`로 Game 씬 위를 덮는다. 최소 표시 시간은 그 컨트롤러의 `minimumCoverSeconds`(2초)를 같이 쓰고, 다음 곡은 창의 Out이 끝난 뒤 시작한다. AppRoot 없이 Game 씬만 띄우면 창이 없어 바로 이어진다.
  Lament Rain의 어노말리 화면은 `Assets/Prefabs/Presentation/AnomalyVolume.prefab`(SongData의 `Presentation Prefab`에 연결됨)이다.
  `SongTransition.AfterResult`는 이 곡을 평소대로 끝내고 결과 화면을 보여 준 뒤, 결과 화면의 어느 버튼(RETRY, NEXT, 곡 선택)을 눌러도 다음 곡을 시작한다. 항상 곡 끝에서 일어나고, 다음 곡은 게이지를 새로 시작하며 점수·콤보를 이어받지 않는다. 다음 곡의 스크립트는 `EnteredFromMusicId`로 어디서 왔는지 안다.
  갈 수 있는 곡이 여럿이면 `NextMusicIds`를 override해 목록으로 적고, `GoToSong`에서 그중 하나를 고른다. 목록에 없는 곡은 무시된다(경고 로그). 미리 불러 두는 곡은 목록에서 아직 잠긴 첫 곡 하나뿐이라, 다른 곡으로 가면 음원을 읽는 동안 잠깐 기다릴 수 있다.
  `play.RecentSongs`는 게임을 켠 뒤 끝까지 플레이한 곡의 목록이다(오래된 것부터, 최대 32곡, 오토 플레이와 코스는 제외, 저장되지 않음). `play.PlayedJustBefore("a", "b")`는 바로 앞에 a, b 순서로 플레이했는지 알려 준다.
  SongData의 `Anomaly Gauge Rule`은 그 곡이 다른 곡에서 넘어와 시작될 때만 쓰는 게이지다. 정하면 캐릭터 능력 없이 그 게이지의 시작값으로 시작하고(앞 곡의 게이지를 이어받지 않음), 비우면 넘어온 게이지를 그대로 쓴다. 곡 선택에서 직접 고르면 쓰이지 않는다.
  진행 이름이 `키/단계` 꼴이면 `키`의 판별 하나가 그 단계들을 모두 연다(`SongScriptGate.CheckKeyOf`). 스크립트의 `Go`에는 이름 전체가 온다.
  Event Note는 음원이 끝난 뒤에 둬도 된다. 곡은 음원 길이와 채보의 마지막 노트(+1000ms)·추가 노트(+1000ms)·Event Note(+100ms) 중 가장 늦은 시각까지 이어진다(`PlayableChartEnd.RequiredTimeMs`). 음원이 끝난 뒤에는 소리 없이 같은 시계가 계속 흐른다.
  대상 곡의 그 난이도가 이미 해금돼 있으면 넘어가지 않는다. 오토 플레이와 연속 도전에서는 넘어가지 않는다.
  넘어간 곡은 일시정지와 빠른 재시작이 막히고, 게이지는 원본 곡이 끝난 값을 이어받는다.
  대상 곡 SongData의 `Presentation Prefab`(그 곡 전용 배경·VFX, Anomaly 연출)은 원본 곡 시작 때 숨긴 채 만들어 두고, 대상 곡 스크립트가 켠다.
  `Designant.cs`는 다른 곡에서 넘어왔을 때만 켠다. 현재 designant의 칸은 비어 있다.
  대상 곡을 끝까지 재생하면 클리어 여부와 관계없이 그 난이도 이하를 해금한다. 중간에 끝나면 해금하지 않는다.
  이 방식이 들어오면서 designant의 Special Hard 도전(`Config.asset`)은 라이브러리 `entries`에서 뺐다. 에셋 파일은 남아 있다.
- 도전 성공 시 대상 곡의 해당 난이도 이하를 누적 해금한다. 순서는 `Easy → Normal → Hard → Chaos → Extra`다.
  예를 들어 Hard 성공은 easy·normal·hard를, Extra 성공은 다섯 난이도 전체를 해금한다.
  이후 낮은 난이도에서 성공해도 기존 해금은 줄어들지 않는다.
  도전 정의와 전용 규칙은 해금 대상 곡별로 `Assets/Data/Music Unlock/<musicId>/`에 모은다.
  현재 `designant/Config.asset`은 도전 조건, `designant/Rule.asset`은 전용 게이지 규칙이다.
  Game 전용 `Assets/Data/Music Unlock/MusicUnlockLibrary.asset`의 `entries`에 Config를 여러 개
  등록하고 Bootstrap의 `AppRoot.musicUnlockLibrary`에 연결한다. 현재는 기존 designant Config 하나를 등록한다.
  선택한 실제 곡 ID·난이도와 대상 곡의 같은 난이도 해금 상태로 도전 하나를 선택한다.
  해당 난이도가 이미 해금된 도전은 제외하므로 일부 난이도만 해금된 곡은 상위 난이도 도전을 유지한다.
  조건이 둘 이상 동시에 맞으면 우선순위가 없으므로 등록 순서로 선택하지 않고 기존 시작 오류 안내로 차단한다.
  null 목록·누락된 Config·같은 Config 중복 등록·잘못된 규칙도 시작 오류로 처리한다.
  등록된 대상 곡의 잠긴 난이도 직접 시작은 차단한다. 일치하는 도전이 없거나 라이브러리가 미연결/비어 있으면
  기존 장착 캐릭터 선택 경로를 사용한다. 라이브러리는 진행이나 세션 상태를 저장하지 않으며 실행 중 자산을 수정하지 않는다.
  선택한 도전은 캐릭터 없이 특수 Hard를 적용하고, 시작 snapshot의 대상 ID로 기존 결과 저장에서 해금한다.
  Auto Play 결과는 기존처럼 해금하지 않는다. 폴더 경로를 기준으로 Config를 자동 검색하지 않는다.
  공통 조건·실행·저장 코드는 기존 Gameplay에 유지한다. 실제 곡 전용 동작이 필요해지면 해당 곡 폴더에
  스크립트를 추가하되 Gameplay 어셈블리 귀속을 함께 연결한다. 빈 스크립트나 공통 코드 복제본은 두지 않는다.
  일반 Normal·Hard 공용 규칙은 기존 `Assets/Settings/Gameplay/Rules/`에 유지한다.
- `requiresPurchase`는 곡의 이용 권한 정책이다. 참이면 사용자 `isOwned`가 있어야 플레이할 수 있다.
  상점 가격은 곡 에셋의 `Price`(`ProductPrice`)로 곡마다 정한다. 단일, AND(All), OR(Any) 조합을 지원하고 재화는 일반 재화(`currency.regular`)와 유료 재화(`currency.paid`, 이름 임시)다. 기억 조각은 가격에 쓸 수 없다.
  소유와 해금은 독립적이다. 유료 히든곡은 소유만으로 공개되지 않으며, 해금만 된 경우 정보는 보이지만
  플레이에는 소유가 필요하다. 무료 일반곡은 두 사용자 값이 없어도 기존처럼 플레이할 수 있다.
  동일한 Game 정책을 곡 선택 화면과 선택한 곡의 Game 준비 경계에서 확인한다.
  ChartMaker의 In-Game Test Play에는 이 이용 제한을 적용하지 않는다.
- 곡 폴더의 채보 파일명은 `Easy.rd`, `Normal.rd`, `Hard.rd`, `Chaos.rd`,
  `Extra.rd` 다섯 개로 고정한다. 존재하는 파일만 해당 난이도로 등록하며 최소
  한 개가 필요하다. 파일명이 난이도 ID를 정한다. ID는 각각
  `easy`·`normal`·`hard`·`chaos`·`extra`이며 `.rd`에는 중복 저장하지 않는다.
- 각 `.rd`는 숫자 `level`과 문자열 `author`를 가진다. `level`은 SongData 레벨의
  초기값으로만 쓰인다. `Extra.rd`는 표시용 문자열 `extraName`도 필수로 가진다.
  기록·해금의 난이도 ID는 표시명과 무관하게 `extra`다.
- 원본 곡 데이터와 채보는 곡 폴더 바로 아래에 둔다. 생성된 실행 패키지만
  채보 폴더의 `rmp/` 하위 폴더에 모은다. 음원과 공통 재킷은 SongData의 에셋 참조다.
- `musicVolumeMultiplier`는 곡별 음악 볼륨 배수이며 범위는 `0`~`2`,
  생략 시 `1`이다. AudioSource 음악 볼륨은 `musicVolumeMultiplier × 0.5`로
  계산한다. 따라서 `0`은 무음, `1`은 `0.5`, `2`는 `1`이다. Music Select
  미리듣기·Game 재생에 적용한다. ChartMaker에는 적용하지 않는다.
  Game에서는 여기에 사용자 BGM 설정(`AppRoot.MusicGain`)을 곱하고 마스터 볼륨은
  AudioListener에서 적용한다. ChartMaker는 Game 사용자 설정을 읽지 않는다.
- `.rd`의 선택적 `jacketFile`은 난이도 전용 재킷이다. 기본 파일명은
  `<difficultyId>.jpg`이다. 기본 파일이 없으면 곡의 `art.jpg`를 사용한다.
  명시한 재킷 파일이 없으면 오류로 처리한다. 파일명에는 폴더 경로를 넣지 않는다.
- 현재 `i`·`designant`는 테스트 콘텐츠이며 레벨·채보 제작자에 미정 값이 있다. 사용자 점수·해금·즐겨찾기와
  세션별 판정 상태는 이 파일에 저장하지 않는다.
- ChartMaker는 곡 폴더 여부를 확인하지 않는다. 고정 파일명·식별자 검사는 카탈로그 갱신이 한다.
  Effect의 정의와 파라미터는 `eventDictionary` 항목 안에서 함께 저장한다.
- 카탈로그 갱신은 곡 폴더마다 `CatalogEntry.asset`(곡 단위 항목)을 만들고 Addressables 그룹
  `Song-<musicId>`(곡 하나에 번들 하나, 라벨 `song`)에 등록한다. 게임은 `SongContentLibrary`가
  이 라벨로 읽어 만든 카탈로그를 쓰며, 씬은 곡 데이터를 직접 참조하지 않는다.
  해금 도전은 `MusicUnlockLibrary.asset`에 넣은 정의가 대상 곡 그룹에 라벨 `song-unlock`으로 등록된다.
- Music Select는 그 카탈로그의 곡마다 `Music Track.prefab`을 실행 중 인스턴스화한다.
  곡명·아티스트·기본 재킷·음악은 같은 SongData에서 온다. 카탈로그 생성 시 고정 이름의 채보 파일을 찾고 ID를 확인하고
  난이도 전용 재킷 또는 기본 재킷을 연결하며,
  난이도 ID·레벨·제작자·Extra 표시명을 기록한다. Music Select는
  EASY/NORMAL/HARD/CHAOS와 Extra를 다섯 Holder에 표시한다. Extra의 이름은
  해당 곡 `Extra.rd`의 `extraName`을 사용한다. 해당 채보가 있는
  Holder만 클릭해 선택할 수 있다. 선택한 곡의 `previewStartMs`부터
  `previewDurationMs` 구간을 재생하고 반복한다. 반복 끝에서는 0.35초 동안
  페이드아웃하고 시작 지점부터 0.35초 동안 페이드인한다. 실제 구간이 짧으면
  페이드 길이를 구간의 절반 이하로 제한한다. 왼쪽/오른쪽 Shift는 사용 가능한
  난이도 사이를 이동한다. 곡 행은 카탈로그에서 실행 중 생성한다.
  곡 행의 기준 위치와 간격은 `Music Track.prefab` 루트 RectTransform의
  Anchored Position과 높이를 사용한다. 위·아래 방향키로 첫 곡과 마지막 곡 사이를
  양방향으로 순환한다. 현재 분류·정렬·필터의 표시곡을 `Track Slots` 높이에 맞춰
  필요한 만큼 반복해서 배치하고, 바깥으로 나간 행은 가린다. 반복 행을 클릭하면
  그 곡을 선택한다. 한 곡만 표시되면 그 곡으로 영역을 채우며 방향키와 반복 행
  클릭은 현재 위치를 유지한다. 표시곡이 없으면 빈 상태 안내를 표시한다.
  `Music Track.prefab`의 Slot 이미지는 프리팹에 배치된 그림을 유지하고 선택 시
  색상만 바꾼다. Medal 자리는 메달 기록과 스프라이트가 준비될 때까지 비활성화한다.
  `Test-01`~`Test-06`은 비활성 상태로 보존한다.
- 곡 폴더나 파일을 가져오면 Editor의 `MusicCatalogBuilder`가 카탈로그를 다시
  만든다. 등록된 채보마다 채보 폴더의 `rmp/`에 `<확장자를 뺀 채보 파일명>.rmp.json` 실행 패키지를
  출력하고 카탈로그의 난이도 항목에 연결한다. 수동으로는
  `REmind/Music/Rebuild Catalog` 메뉴를 쓴다. 여러 곡의 레벨·가격·히든 같은 값은
  `REmind/Music/Song Table` 창에서 표로 고치고 같은 창의 버튼으로 저장과 재생성을 한다. Game 빌드는 메뉴로 시작하든
  Build Profiles 창에서 시작하든 빌드 직전에 반드시 재생성하고
  (`MusicCatalogBuildPreprocessor`), 재생성이 실패하면 빌드를 멈춘다. 곡 번들은 재생성 직후
  Addressables가 같은 빌드 안에서 만들어 `StreamingAssets/aa`에 넣는다. ChartMaker
  빌드는 재생성하지 않고 곡 번들도 넣지 않는다. 잘못된 곡 식별자나 누락된 재킷·음악·채보는 오류로
  알린다. 파일을 가져올 때의 자동 재생성이 실패하면 카탈로그와 `rmp/`가 이전
  내용으로 남으며, Console에 "Music catalog rebuild FAILED" 오류가 뜬다.
  그 상태로 에디터에서 Play를 누르면 `MusicCatalogPlayGuard`가 창을 띄워 Play를
  취소하거나 그대로 진행할지 묻는다(ChartMaker·TestPlay 씬과 batchmode는 묻지 않는다).
  재생성이 성공하면 풀린다. 에디터를 다시 켜면 실패 기록은 사라진다.
  Game 빌드는 파일 시스템의 `Assets/Data/Music`을 직접 순회하지 않는다.
- Music Select의 Play는 선택 ID를 `AppRoot`에 기록하고 Game으로 이동한다.
  Game은 카탈로그의 패키지 ID와 선택 ID를 대조하고 음원·곡 볼륨과 함께 세션을
  준비한 뒤 재생한다. `REmind/Build I Song Runtime Package`는 `i`만 별도로
  출력하는 개발용 명령으로 남아 있다.
- 결과의 곡·난이도별 최고 점수·랭크·클리어 이력·플레이 횟수·최고 콤보와 곡 즐겨찾기는
  `Application.persistentDataPath/player-progress-v1.json`에 저장한다.
  파일 이름은 유지하고 내부 저장 형식은 버전 7이다. `songAccess`에는 곡별 `musicId`, `isOwned`,
  `unlockedDifficultyIds`(해금 난이도 ID 목록)와 기존 전체 해금 값 `isUnlocked`를 저장한다.
  버전 1·2를 읽을 때 기록·즐겨찾기·캐릭터를 보존하며 곡 이용 상태는 빈 목록으로 시작한다.
  버전 3의 `isUnlocked: true`는 이후에도 전체 난이도 해금으로 유지한다.
  버전 3 이상에서 필수 곡 상태 목록이 없거나, 버전 4 이상에서 난이도 목록이 누락·손상된 경우 오류로 처리한다.
  버전 1~4의 클리어 기록은 기억 조각 잔액으로 한 번 옮긴다. 버전 5부터 `inventory`의 저장 잔액을 사용하며 목록 누락·손상은 오류다.
  버전 6은 시도 ID가 있는 결과의 중복 정산을 막기 위해 `settlements`를 저장한다. 버전 1~5는 빈 목록으로 이행한다.
  같은 ID로 같은 결과를 다시 보내면 중복 반영하지 않고, 다른 결과를 보내면 거부한다. [인벤토리와 정산](Inventory.md) 참조.
  쓰기 전 임시 파일과 이전 파일 백업을 사용하며, 소유·해금 변경은 저장 성공 후 메모리에 반영한다.
  `LocalPlayerDataStore.SetSongOwned`는 해금을 보존해 소유만 변경한다. `SetSongUnlocked`는 소유를 유지하며
  전체 해금 또는 해금 초기화를 수행한다. 도전 성공 정산은 기존 해금 목록에 해당 난이도 이하를 추가한다.
  `TryPurchaseSong`은 호출자가 정한 가격 조합(`ProductPrice`)을 차감하고 소유를 한 번의 쓰기로 저장한다. Any 가격은 적힌 순서대로 낼 수 있는 첫 재화로 낸다.
  이미 소유한 곡은 다시 차감하지 않고, 잔액 부족·쓰기 실패 시 메모리와 파일 모두 바뀌지 않는다.
  가격·재화 정책과 상점·스토리팩 UI 연결은 아직 없다.
  버전 7은 곡·난이도별 `bestLamp`(없음 0, Easy 1, Normal 2, Hard 3, AM 4, PM 5)를 저장한다.
  이전 파일은 기존 최고 점수·랭크·클리어 여부와 보상을 보존한다. 과거 게이지와 판정 내역을 알 수 없어
  램프는 0으로 시작한다. 기존 클리어에 램프가 처음 붙어도 기억 조각을 다시 지급하지 않는다.
  Music Select는 최고 점수·랭크, 별도로 갱신한 최고 램프와 곡의 즐겨찾기를 보여 준다.
  실패도 플레이 횟수에 포함한다. Auto Play 결과는 Result에서 표시하되 진행에는
  기록하지 않는다. 첫 클리어는 저장 전 이력과 비교해 기억 조각 1개를 기록·해금과
  함께 저장한다. 보유 수량은 저장된 잔액을 읽으며, 소비 후 재클리어해도 재지급하지 않는다.
  버전 10부터 기억 조각은 곡·난이도(Easy~Chaos)당 1개이고 클리어한 난이도 아래 것도 함께 지급한다(`memoryFragments`에 받은 난이도를 저장, Extra 제외, Normal 램프 이상만). 클리어마다 일반 재화 1을 함께 지급한다. `startingItemsGranted`는 시작 재화를 한 번만 주기 위한 표시다.
  버전 1~9 파일은 클리어 기록으로 조각 수를 다시 계산한다(예전에 쓴 조각은 되돌아오고 Extra 클리어분은 빠진다).
  소비 API는 있으나 소비 UI와 추가 지급 정책은 아직 연결하지 않았다.
- Game 설정은 `Application.persistentDataPath/player-settings-v1.json`에 별도 저장한다.
  내부 형식은 버전 4다. `GameSettings`가 v1~3을 순서대로 이행한다. v1·2의 Space Tap은 꺼지고,
  v3 이하의 노트 속도·화면 보정·타이밍 표시는 각각 7.5, 0ms, EarlyLate로 초기화한다.
  곡 metadata나 `.rd`에 사용자 음량·키·판정 보정을 복사해 저장하지 않는다.
- `.rd`의 곡·난이도·타이밍 정보가 먼저 나오고, 긴 `notes`와
  `eventDictionary` 배열이 마지막에 나온다. 저장 중 실패에 대비한 `.rd.bak`은
  생길 수 있지만 별도 Effect 본문 파일은 만들지 않는다.

## 곡 연출 부품 (Presentation Prefab에 넣는 것)

둘 다 수치는 임시값이고(2026-12-17) Inspector에서 바꾼다. 프리팹은 `Assets/Prefabs/Presentation/`에 있다.

- `SongAnomalyVolume`(`AnomalyVolume.prefab`): 어노말리(지직임). Volume 효과 조합이다(색 번짐, 화면 휨, 노이즈, 채도 낮춤, 세기 깜빡임). 오브젝트가 켜져 있는 동안 동작하므로 곡 스크립트는 `play.Presentation.SetActive(true)`로 켠다. Volume과 프로필은 실행 중에 만들어지고 씬이나 에셋을 바꾸지 않는다.
- `ScreenShatter`(`ScreenShatter.prefab`): 화면 깨짐과 수복. `Shatter()`로 깨고 `Restore()`로 되돌린다. 깨진 동안 플레이 카메라는 텍스처에 그리고 조각들이 그 텍스처를 보여 주므로 조각 위에서도 플레이가 계속 보인다. 조각 수(`Columns`×`Rows`×2), 맞는 지점, 깨지는 시간·수복 시간, 날아가는 거리, 회전을 Inspector에서 정한다.
  곡 스크립트에서는 `play.Find<ScreenShatter>()?.Shatter();`처럼 부른다. 시점은 채보의 Event Note(`Song script event`의 `OnChartEvent`, 또는 진행 `Go`)로 정한다.
  화면 덮기 방식(Screen Space Overlay) UI는 카메라 뒤에 그려지므로 깨지지 않는다.
