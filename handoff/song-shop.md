---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# 곡 상점 틀

마스터 결정(2026-12-15): 재화는 기억 조각 하나, 파는 것은 곡만, 가격은 곡당 5조각을 기본으로 곡 데이터에서 바꿀 수 있게, 구매곡은 0곡으로 두고 틀부터.

## Done

- 가격: `data.json`의 `purchasePrice`(1 이상, 생략 시 5). `SongContent.PurchasePrice`. `requiresPurchase`가 참인 곡에만 쓰인다.
- 규칙: `SongShop.Build`(순수 C#). `requiresPurchase` 곡만 목록에 넣고, 아직 공개되지 않은 히든곡은 뺀다. 보유 여부와 살 수 있는지를 함께 준다.
- 구매: `AppRoot.TryOpenShop` → 기존 `LocalPlayerDataStore.TryPurchaseSong`(차감과 소유를 한 번에 저장). 저장 실패 시 차감 없음.
- 화면: `ShopOverlayController` + `Assets/Prefabs/UI/ShopOverlay.prefab`(Bootstrap, AppRoot 연결). 목록, 잔액, 상세, 구매 확인 창(기본 선택은 취소).
- 진입: 곡 선택에서 소유만 없는 곡을 시작하려 하면 그 곡에 초점을 둔 상점이 열린다. 닫으면 곡 선택이 접근 상태를 다시 읽는다. `HomeMenuActions.OpenShop()`도 있다.
- 빌더: `ShopOverlayPrefabBuilder`(메뉴 ReMind/Build Shop Overlay).

## Next

- Home에 임시 `SHOP_Button`을 넣었다(마스터 지시, 12-15). Settings 버튼 바로 왼쪽, 같은 줄이고 `HomeMenuActions.OpenShop`에 연결했다. 내비는 Settings에서 왼쪽으로 한 칸. `Home.unity`의 마스터 미커밋 변경 3줄은 그대로이고 추가만 했다. 정식 위치와 모양은 마스터 결정.
- **구매곡이 0곡이라 지금은 게임에서 상점이 열릴 일이 없다.** 곡의 `data.json`에 `"requiresPurchase": true`를 넣으면 그 곡이 상점에 나온다.
- 마스터 눈 확인: 배치, 확인 창.

## Blockers / 미검증

- EditMode 699개 중 698 통과(의도된 빈 채보 1개만 실패). 스모크 `GAME_PLAYMODE_SMOKE_PASSED`.
- 실제 게임 안에서의 구매 흐름(곡 선택에서 열기, 구매 후 재생 가능)은 구매곡이 없어 미검증. 화면 모양 미검증. 미커밋.
- `MusicFolderCreator`의 `_guide` 안내문에는 `purchasePrice` 설명을 아직 넣지 않았다.

## 바뀐 파일

- 새 파일: `Assets/Scripts/Gameplay/Shop/SongShop.cs`, `Assets/Scripts/Gameplay/Demo/ShopOverlayController.cs`, `Assets/Editor/ShopOverlayPrefabBuilder.cs`, `Assets/Prefabs/UI/ShopOverlay.prefab`, `Assets/Tests/EditMode/Gameplay/SongShopTests.cs` (각 .meta, `Assets/Scripts/Gameplay/Shop.meta`)
- 수정: `Assets/Scripts/ChartCoreDomain/SongContent.cs`, `AppRoot.cs`, `HomeMenuActions.cs`, `MusicSelectController.cs`, `Bootstrap.unity`, `Home.unity`(SHOP 버튼 추가분만), `Assets/Docs/MusicContent.md`, `Assets/Docs/Inventory.md`, `handoff/current-state.md`
- AppRoot, HomeMenuActions, MusicSelectController, Bootstrap은 정식 UI·스토리 작업과 같은 파일이다.
