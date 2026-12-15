# 공동 작업 기록

누가 어떤 일을 맡았고 어디까지 끝냈는지 날짜순으로 누적한다. 같은 작업의 마지막 행이 최신 상태다. 작업명을 누르면 담당자, 브랜치, 검증 내용과 남은 일이 열린다.

- `done`만 마스터 확인과 커밋까지 끝난 작업이다. `review`는 담당자 작업을 마치고 검토를 기다리는 상태다. 커밋이 있어도 원문 상태가 review면 그대로 기록한다.
- `todo`는 대기, `in-progress`는 작업 중, `blocked`는 진행이 막힌 상태다. [기록 방법](README.md)과 [현재 상태](current-state.md)를 함께 확인한다.
- 최초 목록은 2026-12-14에 작업별 파일의 updated와 owner를 옮겼다. 같은 날의 순서는 실제 작업 순서를 뜻하지 않는다. 이전 상태와 담당자 별칭은 추정하지 않았다.

| 날짜 | 담당 | 작업 | 상태 | 결과 또는 다음 확인 |
| --- | --- | --- | --- | --- |
| 2026-12-10 | claude | [W9 레거시·전역 상태 정리 (Find 계열 호출)](w9-find-cleanup.md) | done | 씬 검색과 전역 의존 정리 |
| 2026-12-10 | claude | [롱노트 판정선 처리 + 다시 잡기](long-note-clip.md) | done | 유지 몸통을 판정선에서 자르고 다시 잡기 처리 |
| 2026-12-14 | claude | [EditMode 테스트 실패 정리 (테스트 환경 통일)](test-env-unify.md) | done | EditMode 실행 환경 통일과 기존 실패 원인 정리 |
| 2026-12-14 | claude | [Floor 단타 프리팹 연결 맞추기](floor-tap-prefab-link.md) | review | Game과 Test Play의 Floor 단타를 Floor_IG로 통일. 1a2ff4b |
| 2026-12-14 | claude | [Normal 게이지 노트 수 보정](normal-gauge-scale.md) | review | 노트 수 보정 적용. 기준 200과 상하한 검토 필요 |
| 2026-12-14 | claude | [v8 paired Effect 파일 리더 삭제](remove-v8-effect-reader.md) | done | 이전 v8 paired Effect 읽기 경로 제거 |
| 2026-12-14 | claude | [롱노트 구간/틱 판정](long-note-ticks.md) | review | 16분음표 틱과 1/4 비중 적용. 고BPM 실플레이 확인 필요 |
| 2026-12-14 | claude | [멀티 에이전트 인수인계 구조 도입](agent-handoff-setup.md) | done | 작업별 인수인계 규칙과 양식 마련 |
| 2026-12-14 | claude | [스토리 해금 조건 추상화](story-unlock-conditions.md) | review | 조건과 조합 규칙 구현. 화면 연결 대기 |
| 2026-12-14 | claude | [폭풍 게이지 (HealthGaugeType.Storm)](storm-gauge.md) | review | 50% 수치와 전용 설정 적용. non 임시 연결 교체 필요 |
| 2026-12-14 | claude | [폭풍 게이지 디버그 오버레이](storm-gauge-debug-overlay.md) | done | 개발 환경에서 F3으로 수치 표시 전환 |
| 2026-12-14 | claude | [폭풍 게이지 바 (게임 화면)](storm-gauge-bar.md) | review | Storm 전용 임시 바 연결. 배치와 겹침 확인 필요 |
| 2026-12-14 | claude | [플레이어 설정 저장소 + 공용 설정 팝업](player-settings.md) | done | 설정 저장 v4와 공용 팝업 구현 |
| 2026-12-14 | codex | [Game 화면 흐름 설계](game-screen-flow.md) | review | 메뉴, 플레이, 결과와 World 화면 흐름 설계. 구현과 구분 |
| 2026-12-14 | codex | [SS+부터 A까지 랭크 기준 적용](rank-grades.md) | review | 선별 EditMode 72/72. 신규 이미지 연결 보류 |
| 2026-12-14 | codex | [곡·난이도별 최고 램프 저장](clear-lamp.md) | review | v7 최고 램프 독립 저장, Long Scratch 성공 P+ 적용. 실플레이 확인 필요 |
| 2026-12-14 | codex | [세계관 설정집 정리](world-setting.md) | review | 제공된 설정집을 WorldSetting.md로 정리. 3a5f802 |
| 2026-12-14 | codex | [현행 문서 대조](docs-code-sync.md) | review | 판정·게이지·저장·채보 관련 문서 대조. 3a5f802 |
| 2026-12-14 | codex · 게임 시스템 | [공동 작업 기록 도입](work-log-setup.md) | in-progress | 작업별 상태 수집과 누적 기록 규칙 반영 |
| 2026-12-14 | codex · 게임 시스템 | [한 판의 구현 현황과 결정 목록](play-session.md) | in-progress | 판정부터 저장까지 코드와 씬 대조 |
| 2026-12-14 | human | [화면 흐름 결정과 설정창 구성](ui-flow-decisions.md) | todo | 화면 방향 기록. 옵션 키, 빠른 재시작 키·시간 등 결정 대기 |
| 2026-12-14 | codex · 게임 시스템 | [한 판의 구현 현황과 결정 목록](play-session.md) | review | 코드·씬 대조와 검수 목록 작성. Unity 미실행 |
| 2026-12-14 | codex · 게임 시스템 | [공동 작업 기록 도입](work-log-setup.md) | review | 기존 작업 이관과 갱신 규칙 정리. 문서만 변경 |
| 2026-12-14 | codex · 게임 시스템 | [기능별 커밋과 원격 반영](publish-gameplay.md) | in-progress | 원격 기준 확인, 변경 분류 |
| 2026-12-14 | codex · 게임 시스템 | [기능별 커밋과 원격 반영](publish-gameplay.md) | review | 기능 5건과 문서 이력 정리. 선별 EditMode 106/106, 기존 폰트 제외 |
| 2026-12-14 | claude · 인수인계 문서 | [세션 시작 시 스캔 범위 규칙](startup-scan-rule.md) | review | AGENTS.md 13.4와 README에 "시작할 때 전체 스캔 금지, 공동 기록으로 파악, 작업할 부분만 읽기" 추가. 문서만 변경, 미커밋 |
| 2026-12-14 | claude · 인수인계 문서 | [세션 시작 시 스캔 범위 규칙](startup-scan-rule.md) | review | 정정: handoff/ 읽기는 유지. 전체 스캔 금지는 handoff/ 밖의 코드·에셋·문서에만 적용. 문서만 변경, 미커밋 |
| 2026-12-14 | claude · 메뉴 통합 | [곡 선택·결과 화면을 메뉴 통합 시스템에 올리기](menu-nav-select-result.md) | blocked | 조사와 설계안까지. 코드 변경 없음. 정리 묶음 커밋과 마스터의 배치·키 결정 뒤 MusicSelectController, ResultMenuActions, 두 씬을 고친다 |
| 2026-12-14 | claude · 화면 흐름 | [화면 작은 정리 묶음](ui-small-cleanup.md) | review | F10 통일과 레인 키 거부, F 즐겨찾기, Enter 시작, 정렬·필터 라벨, 중복 버튼 2개 끔. 씬 3개는 글자로 수정, Unity 미실행 |
| 2026-12-14 | claude · 화면 흐름 | [화면 작은 정리 묶음](ui-small-cleanup.md) | review | 마스터 지시로 커밋. EditMode 659 중 658 통과(실패 1 = 의도된 빈 채보), 컴파일 오류 0. 실플레이·화면 확인·빌드는 미확인(마스터가 나중에) |
| 2026-12-14 | claude · 메뉴 통합 | [곡 선택·결과 화면을 메뉴 통합 시스템에 올리기](menu-nav-select-result.md) | review | 곡 선택(Play 노드, 좌우 난이도, Enter·Space 시작, Tab 검색창, 왼쪽 Shift 분류)과 결과(RETRY·MUSIC SELECT 한 줄)를 시스템에 연결. 씬은 MenuNavigationSceneBinder로 저장. EditMode 658/659(의도된 1개), 실플레이 미검증, 미커밋 |
| 2026-12-14 | claude · 설정창 | [설정창 확장](settings-expansion.md) | review | 화면 탭(화면 모드·해상도·프레임 제한·FPS), 예약 키(Tab·Enter·방향키 추가), 오른쪽 Shift 옵션 패널, 오프셋 자동 보정, 설정 초기화, 오디오 버퍼. 설정 저장 v5. EditMode 667/668(의도된 1개), 실플레이·빌드 미검증, 미커밋 |
| 2026-12-14 | codex · 게임 시스템 | [Game 정보 구조와 화면 흐름](game-ia.md) | in-progress | IA 흐름도 3개와 화면별 진입·복귀 경로 정리 |
| 2026-12-14 | codex · 게임 시스템 | [Game 정보 구조와 화면 흐름](game-ia.md) | review | GameIA.md에 World·Profile, 한 판, 결과 저장 흐름도 추가. ScreenFlow·PlaySession 조작 갱신. Mermaid 3개 파싱, Unity 미실행 |
| 2026-12-14 | claude · 커밋 정리 | [설정창 확장](settings-expansion.md) | review | 마스터 지시로 커밋(73ab326). 이어서 Game IA 문서도 커밋. 폰트 아틀라스는 제외, push 안 함. 실플레이·빌드 미검증 |
| 2026-12-15 | claude · UI 파이프라인 | [메뉴 단축키를 한 곳으로 모으기](menu-shortcuts.md) | review | 메뉴 키 표를 MenuKeys.cs 하나로, 전달은 MenuNavigationController가 맨 위 범위에만. 곡 선택·설정창·일시정지·Home·알림창 이전, 빠른 재시작은 자리만. 씬·프리팹 변경 없음. EditMode 669/670(의도된 1개), 실플레이 미검증, 미커밋 |
| 2026-12-15 | claude · UI 파이프라인 | [메뉴 단축키를 한 곳으로 모으기](menu-shortcuts.md) | review | 빠른 재시작 추가(마스터 결정: F5 0.5초, 연주 중만, 떼면 취소, 한 번만). F5는 레인 키 예약. 진행 표시는 HUD 글자에 임시. EditMode 672/673(의도된 1개), 실플레이 미검증, 미커밋 |
| 2026-12-15 | claude · UI 파이프라인 | [메뉴 단축키를 한 곳으로 모으기](menu-shortcuts.md) | review | 종료 확인 창 추가(Home 종료 버튼·Esc, 기본 취소, 코드로 만든 임시 모양). 마스터 지시로 단축키·빠른 재시작·종료 확인·기록 4개로 커밋, push 안 함. EditMode 673/674(의도된 1개), 실플레이·빌드 미검증 |
| 2026-12-15 | claude · UI 파이프라인 | [화면 전환 연출 지우기](remove-scene-transition.md) | review | 전환 프리팹 2·애니메이션 7·스크립트 3·에디터 빌더 9·미리보기 씬 2·그림 원본(약 180MB) 삭제, ray_dotted.png만 남김(캐릭터 창 사용). SceneTransitionController는 연출 없는 로더로 축소, Bootstrap 씬 정리. EditMode 673/674(의도된 1개), 스모크는 곡 선택까지 통과 후 기존 NON 게이지 검사에서 멈춤, 실플레이 미검증, 미커밋 |
| 2026-12-15 | claude · UI 파이프라인 | [이미지 에셋 정리안](image-cleanup.md) | blocked | 이미지 378개 중 미사용 209개(68.3MB) 폴더별 목록과 폴더 구조 제안 작성. 파일은 건드리지 않음. 마스터 선택 대기 |
| 2026-12-15 | claude · UI 파이프라인 | [이미지 에셋 정리안](image-cleanup.md) | review | 마스터 선택(추천안)대로 미사용 이미지 194개(약 67.9MB) 삭제, 랭크 보류 13개와 머티리얼 참조 2개는 남김. 랭크는 Art/UI/Rank, 배경은 Art/Backgrounds, 노트는 Art/Sprites/Notes로 이동(GUID 유지), 빌더 경로 3곳 수정. 끊어진 참조 0, EditMode 673/674(의도된 1개), 화면 눈 확인·빌드 미검증, 미커밋 |
| 2026-12-15 | claude · UI 파이프라인 | [화면 전환 연출 지우기](remove-scene-transition.md) | review | 마스터 지시로 전환 연출 삭제와 [이미지 정리](image-cleanup.md)를 따로 커밋. 폰트 아틀라스 제외, push 안 함. 실플레이·화면 확인·빌드 미검증 |
| 2026-12-15 | claude · 카탈로그 빌드 | [rmp 재생성 실패 처리와 빌드 전 자동 재생성](catalog-rebuild-on-build.md) | review | Game 빌드는 어떤 경로든 직전에 카탈로그·rmp를 다시 만들고 실패하면 빌드 중단(MusicCatalogBuildPreprocessor), ChartMaker는 건너뜀. 가져오기 실패는 FAILED 오류로 표시. EditMode 673/674(의도된 1개), Game·Chart 빌드 성공, 깨진 곡으로 빌드 실패 확인. Build Profiles 창 클릭과 에디터 Console 문구는 미검증, 미커밋 |
| 2026-12-15 | claude · 카탈로그 빌드 | [rmp 재생성 실패 처리와 빌드 전 자동 재생성](catalog-rebuild-on-build.md) | review | 마스터 지시로 커밋(23b171d), push 안 함 |
| 2026-12-15 | claude · 카탈로그 빌드 | [규칙에 안 맞는 부분만 빼고 채보 저장](chart-save-drop-invalid.md) | review | ChartMaker 저장이 거부 대신 걸린 Effect·Camera·Knob·예전 Floor만 빼고 저장(ChartSaveSanitizer, 규칙은 기존 저장 검증을 그대로 사용). 레인 노트·BPM·곡 정보는 안 뺌. 뺀 목록(마디·위치·이유)을 Saved with changes 창에 표시, Undo로 복구, 직전 판은 .rd.bak. EditMode 680/681(의도된 1개), ChartMaker 실제 화면은 미검증, 미커밋 |
| 2026-12-15 | claude · UI 파이프라인 | [메뉴 단축키를 한 곳으로 모으기](menu-shortcuts.md) | review | 검증 완료(12-15 마스터 실플레이). 범위: 메뉴 단축키·F10·종료 확인·F5 재시작, [씬 이동](remove-scene-transition.md), [이미지 정리](image-cleanup.md), [화면·오디오 설정](settings-expansion.md), [ChartMaker 저장 결과 창과 Undo](chart-save-drop-invalid.md), [Build Profiles 빌드의 rmp 재생성](catalog-rebuild-on-build.md). 각 작업 파일의 미검증을 검증 완료로 바꿈. push 안 함 |
| 2026-12-15 | claude · ChartMaker 오디오 | [ChartMaker 소리 밀림 조사](chartmaker-audio-latency.md) | blocked | 원인: 화면이 dspTime을 그대로 따르고 출력 지연 보정이 없음, Game 설정(오프셋·버퍼)은 ChartMaker에 미적용. 코드 변경 없음. 지연 ms는 Editor가 열려 있어 미측정. 마스터 선택 대기 |
| 2026-12-15 | claude · ChartMaker 오디오 | [ChartMaker 소리 밀림 조사](chartmaker-audio-latency.md) | review | 마스터 선택대로 오디오 지연 보정값 추가. 화면 시계를 dspTime에서 보정값만큼 늦춤(0~500ms, 5ms 단계, 자동값은 믹서 버퍼), 히트음은 믹서 시계로 분리, Playback 메뉴에 조절 3줄. 채보·Game 영향 없음. ChartMaker 소스 단독 컴파일 오류 0, EditMode·실제 화면 미검증(Editor 열려 있음), 미커밋 |
| 2026-12-15 | claude · 작업 후보 순차 | [폭풍 게이지](storm-gauge.md) | review | 마스터 결정으로 non을 Normal 게이지로 복구(non.asset의 gaugeRule을 Default로, CharacterAbilityStatsTests 기대값 시작 0). Storm 에셋은 남김, 폭풍 캐릭터 전까지 Game에서 폭풍 게이지는 안 나옴. 플레이 스모크 통과(GAME_PLAYMODE_SMOKE_PASSED), 미커밋 |
| 2026-12-15 | claude · 작업 후보 순차 | [rmp 재생성 실패 처리와 빌드 전 자동 재생성](catalog-rebuild-on-build.md) | review | 후속: 가져오기 재생성이 실패한 채 에디터 Play를 누르면 창으로 막음(MusicCatalogPlayGuard, Cancel Play / Play anyway, ChartMaker·TestPlay 씬과 batchmode 제외). 실패 기록은 에디터를 다시 켜면 사라짐. 컴파일·스모크 통과, 창 동작은 미검증, 미커밋 |
| 2026-12-15 | claude · 작업 후보 순차 | [PathCameraRuntimeTests 불안정 원인](path-camera-test-flaky.md) | review | 원인: 테스트가 실제 오디오 시계의 예약 시작(0.2초)에 걸려, 느리면 자동 연주가 리본을 숨김. 테스트용 시계의 예약 지연을 3600초로 둠(단언 그대로, 제품 코드 변경 없음). 600ms 지연으로 재현 후 수정 확인, 미커밋 |
| 2026-12-15 | claude · 작업 후보 순차 | [Manual Test Play 오디오 지연 보정](manual-test-play-audio-delay.md) | review | Manual Test Play도 화면·입력이 dspTime 그대로라 같은 밀림이 있음(코드로 확인). 화면·입력·판정 시계만 ChartMakerAudioDelay만큼 늦춤(ManualTestPlayScene.cs 한 곳). 소리 밀림 스레드의 미커밋 ChartMakerAudioDelay.cs에 의존. EditMode 687/688(의도된 1개, 위 3건 포함), 실제 화면·소리 미검증, 미커밋 |
| 2026-12-15 | claude · 작업 후보 순차 | [종료 확인 창·빠른 재시작 표시 프리팹화와 랭크 이미지](formal-play-ui.md) | review | 종료 창은 ExitConfirmPopup.prefab(Bootstrap, AppRoot 연결), 재시작 표시는 QuickRestartIndicator.prefab(Game의 GameFlowCanvas). 랭크 글자 A+·AA·AA+·S+와 테두리 9종을 곡 선택·결과에 연결, SS·SS+는 그림 없음. 빌더 PlayUiPrefabBuilder. Home.unity는 안 건드림. EditMode 687/688(의도된 1개), 플레이 스모크 통과, 화면 눈 확인 미검증, 미커밋 |
| 2026-12-15 | claude · 작업 후보 순차 | [스토리 읽기 골격](story-reading.md) | in-progress | 마스터 지시로 일시정지. 규칙(StoryList)·카탈로그·저장 v8(readStoryIds)·목록/본문 오버레이 프리팹·Home 버튼·Result 알림 버튼까지 만들고 빌더 실행함. EditMode 692/694: 의도된 1개 + HomeMenuActionsTests의 Story 테스트 1개(예전 "추후 공개" 기대, 새 동작으로 고쳐야 함). 스모크 통과, 화면 미검증, 미커밋 |
| 2026-12-15 | claude · 작업 후보 순차 | [스토리 읽기 골격](story-reading.md) | review | 재개 후 마무리. Home Story 테스트를 새 동작(오버레이 열기, AppRoot 없으면 오류 기록)으로 바꿈. EditMode 693/694(의도된 1개). 세계관 문서에는 편별 글이 없어 sample- 항목 5개 유지. 화면 미검증, 미커밋 |
| 2026-12-15 | claude · 작업 후보 순차 | [ReMind 메뉴 3탭](remind-records.md) | review | 개요·곡별 기록·수집을 조회 전용으로 추가(PlayRecordList 규칙, ReMindRecords.prefab, 빌더 ReMindRecordsBuilder). 가려진 곡·잠긴 난이도는 행과 합계에서 제외. 예전 갤러리 시안은 씬에 남기고 가리기만 함. 저장 형식 변경 없음. EditMode 695/696(의도된 1개), 스모크 통과, 화면 미검증, 미커밋 |
| 2026-12-15 | claude · 작업 후보 순차 | [곡 상점 틀](song-shop.md) | review | 마스터 결정: 기억 조각만, 곡만, 곡당 기본 5조각(data.json purchasePrice로 변경). SongShop 규칙, ShopOverlay.prefab(Bootstrap), 구매 확인 창, 곡 선택에서 미소유 곡 시작 시 상점 열기. 구매곡 0곡이고 Home 버튼은 없음(Home.unity 미변경). EditMode 698/699(의도된 1개), 스모크 통과, 게임 안 구매 흐름·화면 미검증, 미커밋 |
| 2026-12-15 | claude · 작업 후보 순차 | [곡 상점 틀](song-shop.md) | review | 마스터 지시로 Home에 임시 SHOP_Button 추가(Settings 왼쪽, OpenShop 연결, 내비 노드 포함). Home.unity의 마스터 미커밋 3줄은 그대로, 추가만 함. 화면 미검증, 미커밋 |
| 2026-12-15 | claude · 작업 후보 순차 | [곡 데이터 SO 전환](song-data-asset.md) | review | data.json 5개를 SongData 에셋으로 옮기고 삭제. ChartMaker는 .rd만 봄(곡 데이터 검사·음원 찾기·음량 배수 제거). 레벨 원본은 SO(숫자 1~20+0~9 또는 문자열), 카탈로그 갱신 때 .rd에서 난이도 목록 갱신. .rd 헤더 Inspector 추가. EditMode 698/699, 스모크 통과, Inspector·화면 미검증, 미커밋 |
