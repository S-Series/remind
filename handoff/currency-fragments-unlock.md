---
owner: claude
status: review
branch: main
updated: 2026-12-17
---

# 재화 3종, 가격 조합, 기억 조각 규칙, 공용 해금 조건

마스터 결정(2026-12-17)대로 구조만 만든다. 수치는 전부 1, 상점 화면(UI)은 범위 밖.

## Done

- 재화 3종: 일반 `currency.regular`, 유료 `currency.paid`(이름 임시), 기억 조각 `currency.memory_fragment`. 에셋 2개를 `Assets/Data/Items`에 추가하고 `ItemCatalog.asset`에 등록했다(아이콘 없음).
- 가격 조합: `Assets/Scripts/Gameplay/Shop/ProductPrice.cs`. `PriceMode.All`(단일·AND), `Any`(OR). `LocalPlayerDataStore.TryPurchaseSong/TryPurchaseCharacter(catalog, id, ProductPrice)`가 차감과 소유를 한 번에 저장한다. Any는 적힌 순서대로 낼 수 있는 첫 재화로 낸다(고르는 화면이 없어서). 기억 조각은 가격에 넣으면 예외.
- 가격 데이터: 곡은 `SongDataAsset.price`, 캐릭터는 `CharacterDefinitionAsset.price`(비어 있으면 구매 불가). 예전 `purchasePrice`(정수, 기억 조각)는 코드·에셋·`SongContent`·Song Table 창에서 뺐다. 곡 5개와 storm은 "유료 재화 1"로 바꿨다.
- 기억 조각: 곡마다 Easy·Normal·Hard·Chaos 각 1개, 클리어한 난이도 아래 것도 함께 지급. Normal 램프 이상만 준다(Easy 게이지 클리어는 0개, 마스터 12-17. 상수 `MemoryFragmentMinimumLamp`). Extra는 없음(보류). 받은 난이도는 저장의 `memoryFragments`에 남기고 개수는 인벤토리 잔액으로 둔다. `AppRoot.TrySpendMemoryFragments`는 삭제.
- 일반 재화: 클리어 결과마다 +1(오토 제외, 램프 무관, `RegularCurrencyPerClear`). 유료 재화는 게임 안 획득이 없다. 테스트용으로 Play 중 메뉴 ReMind/Test/Grant Paid(Regular) Currency +1.
- 시작 재화: `ItemDefinitionAsset.startingQuantity`(재화마다 Inspector에서 변경). 일반 1, 유료 1, 기억 조각 0. 저장마다 한 번만 준다(`startingItemsGranted`). 이 기능 이전의 기존 저장도 다음 실행 때 한 번 받는다.
- 저장 v10: v1~9는 클리어 기록으로 조각을 다시 계산한다(최고 램프가 Easy인 채보는 제외, 램프 기록이 없는 옛 클리어는 포함). 예전에 쓴 조각은 되돌아오고 Extra 클리어분은 빠진다.
- 공용 해금 조건: `Assets/Scripts/Gameplay/Unlock/`로 옮기고 `IUnlockCondition`, `IUnlockFacts`, `PlayerDataUnlockFacts`로 이름을 바꿨다. `MemoryFragmentsAtLeastCondition(N)` 추가, `StoryCatalog` 규칙 종류에도 `MemoryFragmentsAtLeast`(count) 추가.
- Storm 캐릭터(마스터 12-17, 임시): 이름 Storm, 초상화 없음, 처음부터 보유. `CharacterDefinitionAsset.ownedFromStart`를 켠 캐릭터는 실행 때 `LocalPlayerDataStore.GrantCharacters`로 모든 저장에 지급한다(기존 저장 포함). 규칙은 `StormGameRuleConfig.asset`. 가격은 비웠다(보유 중이라 쓰이지 않음). 초상화가 없으면 캐릭터 창은 초상화 칸을 숨긴다. 미커밋.
- 결과 화면 보상 칸은 이번에 새로 얻은 조각 수를 보여 준다(`AppRoot.LastResultMemoryFragments`).
- 상점·캐릭터 창은 문구만 새 가격·잔액 글자로 바꿨다.

- 2026-12-17 Storm 초기 보유를 로컬 main에 커밋했다(0f88fbf, push 안 함).

## Next

- 히든 곡과 캐릭터 해금을 `IUnlockCondition`에 실제로 연결(어느 곡·캐릭터에 어떤 조건인지 정해진 뒤).
- 곡에 없는 하위 난이도 조각도 함께 준다(곡당 항상 최대 4개). 바꾸려면 채보 유무를 저장소에 넘겨야 한다.
- 상점 화면: OR 가격에서 재화 고르기, 재화별 잔액 표시.

## Blockers / 미검증

- 관련 EditMode 232/232 통과(배치 모드, `Logs/EffectBaselineResults/*-currency`). 전체 EditMode, 빌드, 실제 플레이, 화면 모양은 미실행.
- 새 재화 에셋과 `price` 칸은 YAML로 직접 썼다. Inspector에서 보이는 모양은 미확인.
- 배치 실행 중 Unity가 `remind.slnx`와 `NanumMyeongjo SDF.asset`을 다시 썼다. 이 작업과 무관하니 커밋에서 뺀다.
- 미커밋.
