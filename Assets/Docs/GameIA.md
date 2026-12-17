# ReMind Game 정보 구조와 화면 흐름

2026-12-14 · Game 기준 · main `93193ba` 및 [설정창 확장](../../handoff/settings-expansion.md)의 로컬 변경

[전체 메뉴](#menus) · [한 판의 흐름](#play) · [결과와 기록](#results) · [남은 결정](#decisions)

Home에서 Music을 열면 이야기나 월드 콘텐츠를 거치지 않고 바로 연주할 수 있다. World는 아스트레아의 장소를 탐색하는 메뉴이고, Story는 해금된 이야기를 읽는 메뉴다. 플레이어 개인 정보는 Home의 플레이트에서 열도록 설계했다.

이 문서는 플레이어가 어디서 무엇을 열고 어디로 돌아가는지 설명한다. 화면 안의 배치와 조작은 [화면 설계](ScreenFlow.md), 판정과 게이지는 [한 판의 구현 현황](PlaySession.md)과 [리듬 규칙](RhythmSystem.md)에서 관리한다.

- 실선은 현재 코드 경로다. ‘로컬’은 작업 폴더에 구현됐지만 기준 커밋에 포함되지 않은 기능이다.
- 점선은 설계 중인 경로다. 메뉴 버튼이나 데이터가 있어도 본문이 비어 있으면 점선으로 표시한다.
- 첫 그림은 메뉴의 소속을, 두 번째는 시도 전환을, 세 번째는 데이터의 계산과 저장 조건을 보여 준다. 각 상자가 별도 Unity 씬을 뜻하지는 않는다.

<a id="menus"></a>

## 1. 전체 메뉴

```mermaid
flowchart TD
    Boot["Bootstrap · 시작 준비"] -->|새 입력| Home["Home"]
    Home --> Music["Music · 곡 선택"]
    Home -.-> World["World · 아스트레아 지도"]
    Home -.-> Story["Story · 이야기"]
    Home --> Character["Character · 캐릭터"]
    Home -.-> Records["ReMind · 기록과 수집"]
    Home -.-> Plate["플레이어 플레이트"]
    Home --> Settings["Settings · 설정"]
    Home -->|현재 종료 버튼| Quit["게임 종료"]
    Home -.-> Exit["종료 확인 제안"]

    Music --> Song["곡과 난이도"]
    Song --> Game["Game · 연주"]
    Game --> Result["Result · 결과"]
    Result -->|재도전| Game
    Result -->|곡 선택| Music

    World -.-> Place["2.5D 지도에서 장소 선택"]
    Place -.-> Event["이벤트"]
    Place -.-> Tower["타워 도전"]
    Story -.-> List["공개된 에피소드 목록"]
    List -.-> Reader["본문 열람"]
    Character --> Equip["목록 · 상세 · 장착"]
    Records -.-> History["플레이 기록 · 클리어 현황"]
    Records -.-> Items["수집 현황 · 기억 조각"]
    Plate -.-> Profile["Profile · 내 정보"]
    Profile -.-> Style["플레이트 꾸미기 후보"]
    Settings --> Tabs["게임플레이 · 오디오 · 조작"]
    Settings --> Display["화면 설정 · 로컬"]
    Exit -.->|취소| Home
    Exit -.->|확인| Quit

    classDef hub fill:#233b61,color:#fff,stroke:#94baff
    classDef active fill:#175449,color:#fff,stroke:#6cd5bd
    classDef plan fill:#51416b,color:#fff,stroke:#c5b2e7
    class Home,Boot hub
    class Music,Song,Game,Result active
    class World,Place,Event,Tower,Story,List,Reader,Records,History,Items,Plate,Profile,Style plan
```

### 메뉴별 진입과 복귀

| 진입점 | 플레이어가 하는 일 | 닫거나 완료하면 |
| --- | --- | --- |
| Music | 검색·분류·정렬·필터를 사용하고 곡과 난이도를 고른다. | 곡 선택에서 Esc로 Home에 돌아간다. 선택한 곡의 기록은 정산 후 다시 읽는다. |
| World | 아스트레아의 2.5D 지도에서 장소를 눌러 이벤트나 타워를 연다. Online은 같은 기능의 이름 후보였다. | 장소 상세를 닫으면 같은 지도 위치로 돌아가는 안이다. 도전 후 복귀는 미정이다. |
| Story | 해금된 편을 목록에서 읽는다. 현재는 임시 샘플 항목으로 목록과 본문이 열린다. | 목록에서 연 본문은 목록으로, 결과에서 연 본문은 같은 결과로 돌아가는 설계다. |
| Character | 캐릭터 정보를 살펴보고 장착한다. | 취소하면 이전 장착을 유지한다. 연주에 쓸 규칙은 곡을 시작할 때 고정한다. |
| ReMind | 곡별 기록, 클리어 현황과 수집 내역을 살펴본다. 현재는 3탭(개요·곡별 기록·수집)이 임시 배치로 들어가 있다. | Home으로 돌아간다. 이야기 다시 보기는 Story에서 맡는다. |
| 플레이어 플레이트 | Profile을 연다. 표시할 정보와 꾸미기 범위는 제안 단계다. | Home으로 돌아간다. 별도의 최상위 Profile 버튼은 두지 않는 안이다. |
| 설정 | Home·곡 선택·일시정지에서 공용 팝업을 연다. | 열기 직전의 화면으로 돌아간다. 일시정지에서 열었다면 곡은 계속 멈춰 있다. |

World의 지도는 콘텐츠 진입에만 사용한다. Story 해금은 곡 클리어 등의 조건을 사용한다. 곡 선택의 ‘이벤트’ 분류와 World의 이벤트 참여도 구분한다. 세계관 지명은 [세계관 설정집](WorldSetting.md)을 참고하며 장소별 콘텐츠는 아직 배정하지 않았다.

<a id="play"></a>

## 2. 곡 선택부터 결과까지

```mermaid
flowchart TD
    M["Music · 곡과 난이도 선택"] -->|Tab 또는 왼쪽 Shift| Find["검색 또는 분류"]
    Find -->|닫기| M
    M -->|오른쪽 Shift| Options["플레이 옵션 · 로컬"]
    Options -->|오른쪽 Shift 또는 Esc| M
    M -->|F10| SelectSettings["설정 · 곡 선택에서 열기"]
    SelectSettings -->|닫기| M
    M -->|Enter 또는 Space| Load["곡과 채보 로딩"]
    Load -->|준비 성공| Init["새 시도 · 캐릭터와 규칙 확정"]
    Load -->|준비 실패| Error["오류 안내"]
    Error --> M
    Init --> Play["Game · 연주"]
    Play -->|Esc| Pause["일시정지"]
    Pause -->|계속| Play
    Pause -->|설정| PauseSettings["설정 · 일시정지에서 열기"]
    PauseSettings -->|닫기| Pause
    Pause -->|처음부터| Init
    Pause -->|중단 · 정산 없음| M
    Play -.->|길게 눌러 빠른 재시작| Init
    Play -->|완주 또는 즉시 실패| Snapshot["이번 시도의 결과 확정"]
    Snapshot -->|직접 플레이| Save["기록과 보상 정산"]
    Snapshot -->|자동 플레이 사용| Result["Result"]
    Save -->|저장 성공| Result
    Save -->|저장 실패| RetrySave["미저장 결과 보관"]
    RetrySave -->|같은 시도 ID로 재시도| Save
    RetrySave -->|Esc · 미저장 결과 포기| M
    Result -->|RETRY| Load
    Result -->|MUSIC SELECT| M
    Result -.-> Detail["판정 상세"]
    Detail -.->|닫기| Result
    Result -.-> Reader["새 이야기 열람"]
    Reader -.->|닫기| Result

    classDef active fill:#175449,color:#fff,stroke:#6cd5bd
    classDef warn fill:#713544,color:#fff,stroke:#ff9fae
    class M,Play,Result active
    class Error,RetrySave warn
```

### 조작과 상태 유지

- 곡 선택에서는 위아래로 곡을, 좌우로 난이도를 바꾼다. Tab은 검색, 왼쪽 Shift는 분류, 오른쪽 Shift는 빠른 옵션이다. 연주 중 양쪽 Shift는 기본 Scratch 입력이다.
- 빠른 옵션은 노트 속도, 오디오 오프셋, 화면 보정, 판정 타이밍 표시만 다룬다. 공용 설정의 같은 값을 읽고 쓴다. 캐릭터 선택은 현재 이 네 항목에 포함되지 않는다.
- 계속하기는 곡 시각과 판정을 유지한다. 처음부터는 같은 Game 안에서 시도를 교체한다. 결과의 RETRY는 Game에 다시 진입하므로 다음 곡부터 적용되는 설정을 읽는다.
- 연주 중 빠른 재시작은 길게 누르고 감점 없이 실행하는 방향이다. 키와 시간은 미확정이다. 저장 재시도는 연주를 다시 시작하지 않는다.
- 결과에서 판정 상세나 이야기를 열 때는 결과를 유지한다. 닫을 때 저장과 보상 처리를 다시 호출하지 않는다.

근거는 [곡 선택·결과 메뉴 통합](../../handoff/menu-nav-select-result.md), [게임 흐름](../Scripts/Gameplay/Demo/GameFlowController.cs), [곡 선택 조작](../Scripts/Gameplay/Demo/MusicSelectController.cs)이다.

<a id="results"></a>

## 3. 결과 산출과 저장

```mermaid
flowchart TD
    Input["판정과 게이지 변화"] --> Ratio["가중 달성률"]
    Ratio --> Score["점수 · 만점 1,000,000"]
    Ratio --> Rank["랭크 · 반올림 전 비율"]
    Input --> Combo["최고 콤보"]
    Input --> Outcome{"클리어 성공?"}
    Extra["곡별 시스템 게이지 · 미정"] -.-> Outcome
    Outcome -->|실패| None["이번 램프 없음"]
    Outcome -->|성공| Perfect{"모두 P 이상?"}
    Perfect -->|예| PM["PM · Pure Memorized"]
    Perfect -->|아니요| NoMiss{"Miss 0개?"}
    NoMiss -->|예| AM["AM · All Memorized"]
    NoMiss -->|아니요| Gauge{"게이지 종류"}
    Gauge -->|Easy| Easy["Easy Clear"]
    Gauge -->|Normal| Normal["Normal Clear"]
    Gauge -->|Hard · Special Hard · Storm| Hard["Hard Clear"]
    PM --> Lamp["이전 램프보다 높을 때만 교체"]
    AM --> Lamp
    Easy --> Lamp
    Normal --> Lamp
    Hard --> Lamp
    Score --> Best["최고 점수 갱신 시 점수와 랭크 교체"]
    Rank --> Best
    Best --> Record["곡 ID와 난이도 ID별 진행 기록"]
    Lamp --> Record
    Combo -->|최댓값 유지| Record
    None -->|기존 램프 보존| Record
    Outcome -->|플레이 횟수와 클리어 이력| Record

    classDef pm fill:#303462,color:#fff,stroke:#b5baff
    classDef am fill:#775b24,color:#fff,stroke:#ffe394
    classDef easy fill:#285c47,color:#fff,stroke:#85dfa5
    classDef normal fill:#294c79,color:#fff,stroke:#85baff
    classDef hard fill:#783740,color:#fff,stroke:#ff9292
    class PM pm
    class AM am
    class Easy easy
    class Normal normal
    class Hard hard
```

이 그림은 판정이 있는 직접 플레이의 정산 경로다. 자동 플레이는 램프·기록·보상·해금에서 제외한다. 중단한 시도는 결과를 만들지 않는다.

| 항목 | 적용 기준 |
| --- | --- |
| 점수 | P+ 100%, P 99%, Great 50%, Miss 0%. 16분음표 틱은 점수와 게이지에서 탭의 1/4, 콤보와 판정 개수에서는 1개다. |
| 랭크 | SSS+ 100%, SSS 99.75%, SS+ 99.5%, SS 99%, S+ 98.5%, S 98%, AA+ 97.5%, AA 97%, A+ 96%, A 95% 이상. 그 아래는 B 80%, C 70% 이상, 나머지는 D다. |
| 램프 | PM, AM, Hard, Normal, Easy 순서로 높은 램프 하나를 보존한다. 최고 점수와 독립적으로 갱신한다. |
| 정산 | 실패도 횟수·점수·최고 콤보에 반영한다. 클리어하면 그 곡의 해당 난이도와 그 아래 난이도(Easy·Normal·Hard·Chaos, 각 한 번)의 기억 조각을 1개씩 지급한다(Extra 제외). 해당하는 해금 조건도 같은 시도에서 처리한다. |

### 같은 곡과 난이도를 두 번 플레이한 예

| 순서 | 이번 판의 결과 | 곡 선택에서 볼 최고 기록 |
| --- | --- | --- |
| 첫 클리어 | 전부 P로 99% · SS · PM | 990,000점 · SS · PM |
| 두 번째 클리어 | 같은 비중의 100개 중 P+ 99개, Great 1개로 99.5% · SS+ · AM | 995,000점 · SS+ · PM |

두 번째 결과에는 AM이 표시되고 최고 램프는 PM으로 남는다. 기존 점수와 같은 점수라면 저장된 랭크를 유지한다. 신규 랭크의 임시 이미지는 연결하지 않는다. 저장 규칙은 [램프 기록](../../handoff/clear-lamp.md)과 [랭크 기록](../../handoff/rank-grades.md)을 따른다.

<a id="decisions"></a>

## 4. 남은 결정

1. World에서 장소별 콘텐츠와 도전 종료 후 돌아갈 위치를 정한다. 일반 곡 선택으로 복귀할지 지도에서 진행 상황을 보여 줄지 검토한다.
2. Profile에 표시할 개인 정보와 꾸미기 범위, ReMind에 남길 통계·수집 항목을 나눈다.
3. 무미스일 때 게이지가 소진되지 않는 원칙을 어떻게 보장할지 정한다. 시스템 게이지와 캐릭터 게이지의 실패 조건이 다를 때의 처리도 정한다.
4. 빠른 재시작 키와 시간, 판정 상세의 집계 범위, 결과에서 새 이야기가 여러 편 열릴 때의 목록 동작을 정한다.
