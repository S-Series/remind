---
owner: claude
status: review
branch: main
updated: 2026-12-22
---

# 라이브 패치 1단계 (곡을 Addressables 로컬 그룹으로)

기존 5곡을 Addressables 로컬 그룹으로 옮기고 곡·해금 데이터 로딩을 Addressables 경유로 바꾼다. 겉보기 동작은 그대로다. 원격 다운로드와 UI는 2~3단계다.

마스터 확정 설계(12-22): 패치 대상은 곡 콘텐츠와 곡의 해금 조건·가격. 기존 5곡은 빌드 내장, 이후 곡은 원격, 오프라인 플레이 가능. 내장 곡 그룹은 Prevent Updates. 곡 하나당 번들 하나. ChartMaker 제품은 영향 없음.

## Done

- `com.unity.addressables` 2.9.1 추가(Unity 6000.3.15f1 에디터가 권장하는 버전). `REmind.Gameplay.asmdef`에 `Unity.Addressables`, `Unity.ResourceManager` 참조 추가.
- 곡 단위 항목 `MusicCatalogSong`(곡 폴더의 `CatalogEntry.asset`, 생성물)을 만들었다. 곡마다 그룹 `Song-<musicId>` 하나, 항목 하나(라벨 `song`)다. 음원·자켓·SongData·rmp는 항목이 참조하므로 같은 번들에 따라 들어간다. 그룹은 로컬 빌드/로드 경로, Pack Together, Prevent Updates(StaticContent)다.
- 런타임 진입점 `SongContentLibrary`(Catalog, Unlocks)가 라벨로 읽어 `MusicCatalog`와 `MusicUnlockLibrary`를 만든다. `MusicCatalog.Songs`, `FindSong`, `MusicCatalogEntry` 등 기존 API는 그대로다.
- 소비 코드 5곳(AppRoot, MusicSelectController, DemoPlayController, ResultScenePresenter, ReMindRecordsController)의 카탈로그 SerializeField를 없애고 Awake/Start에서 진입점에서 받게 했다. 씬 5개와 ReMindRecords 프리팹의 옛 참조 줄을 지웠다. `Assets/Data/Music/MusicCatalog.asset`은 삭제했다.
- `DemoPlayController`에 `playsCatalogSong`(bool)을 추가하고 Game 씬만 켰다. 전에는 "카탈로그 참조가 있으면 선택 곡, 없으면 세션에 설정된 채보"였는데 참조가 없어져서 그 구분을 값으로 남긴 것이다. DemoPlay 고정 씬 2개는 꺼진 채 그대로 동작한다.
- `MusicCatalogBuilder.Rebuild`가 항목 에셋과 Addressables 그룹 등록까지 만든다. draft 제외, rmp 재생성, 실패 시 빌드 중단, PlayGuard는 그대로다. 카탈로그에서 빠진 곡은 항목 에셋과 그룹을 지운다. 포스트프로세서는 `CatalogEntry.asset` 변경을 무시한다(자기 출력이라 무한 재생성 방지).
- 해금 정의는 `Assets/Data/Music Unlock/MusicUnlockLibrary.asset`을 작성용 목록으로 남겼다. Rebuild가 그 목록의 정의를 대상 곡 그룹에 라벨 `song-unlock`으로 등록한다. 지금 목록은 비어 있어 등록된 것이 없다(12-16 결정 그대로, 동작 변화 없음).
- 빌드: 카탈로그 재생성을 `IPreprocessBuildWithReport`에서 `BuildPlayerProcessor`(order 0)로 옮겼다. Addressables 콘텐츠 빌드가 `BuildPlayerProcessor`(order 1)에서 돌아서, 전 방식이면 번들이 먼저 만들어지고 재생성이 뒤에 돌아 옛 내용이 빌드에 들어간다. 설정은 `BuildAddressablesWithPlayerBuild = BuildWithPlayer`다.
- ChartMaker 빌드는 Addressables 빌드를 건너뛰고(`BuildAddressablesOverride`), 앞선 Game 빌드가 남긴 `Library/com.unity.addressables/aa/<플랫폼>` 폴더를 지운다. Addressables가 그 폴더를 있는 대로 플레이어에 복사하기 때문이다.
- 에디터 도구: ReMindRecordsBuilder, ResultSceneDataBinder, ShopOverlayPrefabBuilder에서 카탈로그 연결을 뺐다. REmindBaselineChecks는 `MusicCatalogBuilder.LoadCatalog()`(항목 에셋을 직접 읽음)로 검사한다. PlayableGameSmokeRunner는 그대로 동작해서 손대지 않았다.
- 테스트: SongUnlockChallengeIntegrationTests에서 "Bootstrap 씬의 AppRoot가 라이브러리 에셋을 가리킨다" 검사를 뺐다(씬이 더는 들고 있지 않다). ResultScenePresenterTests는 고칠 것이 없었다.
- 문서: `Assets/Docs/MusicContent.md`에 새 구조를 반영했다.

### 정한 것과 이유

- 로딩은 동기(`WaitForCompletion`)다. 내장 번들은 디스크에 있고, 씬들이 Awake/Start에서 바로 카탈로그를 읽는다. 비동기로 하면 5개 화면의 초기화 순서를 다 바꿔야 한다. 2단계에서 원격 곡은 부트스트랩에서 미리 받아 두면 이 동기 로딩은 캐시에서 읽는다.
- 소비 코드는 Awake/Start에서 한 번 받는다(지연 프로퍼티 아님). EditMode 테스트는 Awake를 돌리지 않고 필드를 직접 넣거나 비워 두므로, 테스트가 Addressables를 건드리지 않고 기존 테스트가 그대로 통과한다.
- 명시 항목은 곡당 `CatalogEntry.asset` 하나뿐이다. 폴더째 등록하면 `.rd`, `.bak`까지 번들에 들어간다.
- 주소는 기본값(에셋 경로)이다. 라벨로만 읽으므로 따로 정하지 않았다.
- 그룹 스키마 값은 그룹을 처음 만들 때만 넣는다. 2단계에서 특정 그룹을 원격으로 바꿔도 Rebuild가 되돌리지 않는다.

### 검증 (12-22, 마스터 PC, Unity 6000.3.15f1 batchmode)

- 컴파일 오류 0. `MusicCatalogBuilder.Rebuild` 실행: "Music catalog rebuilt: 5 songs."
- 관련 EditMode 195개 중 194 통과. 실패 1개는 기준선의 의도된 빈 채보 `EffectBaselineTests.Acceptance("GameScene_WiresFullSongAndFlow")`다. 결과: `Logs/LivePatch/tests1.xml`.
  대상: ResultScenePresenter, SongUnlockChallengeIntegration, SongShop, MusicSelectScroll, GameNoticePopup, SongAccessPolicy, SongPurchaseAndUnlockPersistence, CharacterSelectionIntegration, GameFlowBoundary, ItemInventory, PlayRecordList, ExtraNoteLook, AirNoteHeightGameplay, LongCMRibbon, GameComponentDisable, CenterTapInputRouter, EffectBaseline.
- 에디터 Play 스모크 `PlayableGameSmokeRunner.Run`: `GAME_PLAYMODE_SMOKE_PASSED`(Bootstrap → Home → 곡 선택 → 플레이 → 결과). `Logs/LivePatch/smoke.log`.
- Game 빌드 성공. 재생성 → Addressables 빌드 순서를 로그로 확인. `StreamingAssets/aa/StandaloneWindows64`에 곡 번들 5개(2.4~5.2MB)와 monoscripts 번들 1개.
- 빌드한 `ReMind.exe`를 `-batchmode -nographics`로 25초 실행: 로그에 오류 없음.
- ChartMaker 빌드 성공. `StreamingAssets` 폴더 없음(곡 번들 미포함).

## Next

- 미검증: 빌드한 Game에서 손으로 곡 선택 → 플레이 → 결과, 상점, ReMind 기록 화면. (빌드본은 실행 후 오류 없음까지만 확인했다. 에디터 Play는 스모크로 통과.)
- 미검증: 해금 정의가 실제로 등록되는 경로(목록이 비어 있어 Rebuild의 `song-unlock` 등록 분기는 실행된 적이 없다).
- 미실행: EditMode 전체.
- 추천 커밋 단위는 아래. `remind.slnx`와 `Assets/Art/Fonts/NanumMyeongjo SDF.asset`은 Unity가 다시 쓴 것이라 뺀다. `ProjectSettings/GraphicsSettings.asset` 등 내용 차이 없이 M으로 보이는 파일(줄바꿈만 다름)도 뺀다.
  1. `feat: load songs and unlock challenges through Addressables` — Packages/manifest.json, packages-lock.json, ProjectSettings/EditorBuildSettings.asset, Assets/AddressableAssetsData(+meta), Assets/Data/Music/*/CatalogEntry.asset(+meta), MusicCatalog.asset 삭제, Assets/Scripts/Gameplay 변경 8개와 새 파일 2개(+meta), Assets/Editor 5개, 씬 5개, ReMindRecords.prefab, SongUnlockChallengeIntegrationTests.cs, Assets/Docs/MusicContent.md. (코드와 씬·에셋이 서로 맞물려 나누면 중간 커밋이 깨진다.)
  2. `docs(handoff): live patch stage 1` — handoff/live-patch-addressables.md, handoff/work-log.md.

### 2단계로 넘길 메모 (원격 그룹, 원격 카탈로그, 로컬 호스팅 테스트)

- `.gitignore`가 `Assets/AddressableAssetsData/*/*.bin*`을 무시한다. 내장 곡을 콘텐츠 업데이트로 고치려면 릴리스 빌드의 `addressables_content_state.bin`을 보관해야 하므로, 보관 위치(저장소에 넣을지, 릴리스 산출물로 둘지)를 정해야 한다.
- 원격 카탈로그는 꺼져 있다(`m_BuildRemoteCatalog: 0`). 켜면서 프로필의 Remote.LoadPath(나중에 Cloudflare R2 주소)와 카탈로그 버전 규칙을 정한다.
- 새 곡을 원격 그룹으로 만들려면 `SyncAddressables`가 그룹을 만들 때 로컬/원격을 고르는 기준이 필요하다(예: SongData에 값 하나, 또는 내장 곡 ID 목록). 지금은 전부 로컬로 만든다.
- 동기 로딩은 받아 둔(캐시된) 번들에는 문제없지만 받지 않은 원격 번들을 만나면 그 자리에서 다운로드를 기다린다. 부트스트랩에서 카탈로그 갱신과 다운로드(`GetDownloadSizeAsync`, `DownloadDependenciesAsync`)를 끝낸 뒤 `SongContentLibrary`를 처음 읽게 해야 한다. 오프라인이면 내장 곡과 받아 둔 곡만으로 카탈로그를 만들어야 하므로, 받지 않은 곡의 location을 걸러내는 처리가 필요하다(지금은 하나라도 실패하면 카탈로그 전체가 null이다).
- `SongContentLibrary`는 한 번 만든 카탈로그를 계속 쓴다. 실행 중에 곡을 받으면 다시 만들 방법(초기화 메서드)이 필요하다.
- `lament_rain`의 SongData가 `presentationPrefab`을 참조한다. 프리팹이 쓰는 공용 에셋(머티리얼, 셰이더, 폰트 등)이 본체와 번들에 중복으로 들어갈 수 있다. Addressables Analyze의 중복 의존성 검사로 확인한다. 프리팹의 스크립트는 본체 빌드에 있어야 하므로, 새 스크립트가 필요한 곡 연출은 콘텐츠 패치만으로는 못 낸다.
- 곡별 스크립트(`Designant.cs`, `LamentRain.cs`)와 SongScripts는 코드라 본체 빌드다. 원격으로 추가한 곡은 곡 스크립트가 없는 곡만 가능하다.
- 코스(CourseDefinition)는 본체이고 곡을 musicId로 가리킨다. 원격 곡을 코스에 넣으면 그 곡이 없을 때의 처리가 필요하다.
- ChartMaker 빌드가 `Library/com.unity.addressables/aa/<플랫폼>`을 지우므로, 에디터 Play Mode Script를 "Use Existing Build"로 쓸 때는 ChartMaker 빌드 뒤에 콘텐츠를 다시 빌드해야 한다. 기본값 "Use Asset Database"에서는 상관없다.
- 로컬 호스팅 테스트는 Addressables Hosting 창 또는 정적 파일 서버로 `ServerData/<플랫폼>`을 띄우면 된다. `ServerData/`는 `.gitignore`에 없으니 추가를 검토한다.

## Blockers

- 없음
