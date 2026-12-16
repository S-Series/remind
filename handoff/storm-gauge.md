---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# 폭풍 게이지 (HealthGaugeType.Storm)

라이프 게이지 자리를 폭풍 게이지로 바꾸는 규칙. 시작 100, 채보 시간에 따라 감소, 판정별 증감, Miss 관성, 곡 끝에 0보다 크면 클리어.

## 보정식

기준 채보: 노트 1000개, 길이 120초 (`StormGaugeSettings`에서 조절).

- 노트 배율 = 1000 / 보정용 노트 수. 가중치 합을 반올림해 노트 수로 쓰고, 틱의 판정 증감과 Miss 관성 누적은 탭의 1/4로 계산한다.
- 길이 배율 = 120초 / 채보 길이(마지막 판정 시각). 초당 감소량은 0.75에 길이 배율을 곱한다.
- 관성 반감기 = 800ms × (노트 배율 / 길이 배율) = 평균 노트 간격 비율. "짧은 시간에 여러 번"을 노트 개수 기준으로 같게 맞춘다.
- 두 배율 모두 0.25~4로 제한 (아주 짧거나 성긴 채보 보호).
- 체력 35 이하 판단은 배율 없이 절대값.
- 2026-12-10 마스터 지시: 감소·증감 수치를 모두 10%로 낮춤 (초당 감소 0.15, P+ 0.25, P 0.2, Great 0.1, Miss -0.9, 저체력 Miss -0.5). 관성 값(반감기 800ms, k 0.5, 상한 x3)과 기준값(시작 100, 저체력 35, 노트 1000, 120초)은 그대로. 코드 기본값과 `DefaultGameRuleConfig.asset`에 반영, Unity 미실행.
- 2026-12-14 마스터 결정: 원래 값의 50%로 확정 (초당 감소 0.75, P+ +1.25, P +1, Great +0.5, Miss -4.5, 체력 35 이하 Miss -2.5). 기준 길이에서 시간 감소 총량은 90이다. 실패까지의 Miss 횟수는 입력 간격·틱·회복에 따라 달라진다.
- 2026-12-14: 전용 에셋 `StormGameRuleConfig.asset`(시작 100)을 만들고 `DefaultGameRuleConfig.asset`은 Normal로 되돌림. 그동안 Default가 Storm + 시작 0이라 폭풍이 0에서 시작했다. 폭풍 캐릭터가 생기기 전까지 임시로 `non.asset`의 gaugeRule이 Storm 에셋을 가리킨다(제거 조건: 폭풍 캐릭터를 고를 수 있게 되면 non을 Default로 되돌린다).

- 2026-12-15 마스터 결정: `non`은 Normal 게이지. `non.asset`의 gaugeRule을 `DefaultGameRuleConfig.asset`으로 되돌리고 `CharacterAbilityStatsTests`의 기대값도 Normal 시작 0으로 복구했다. `StormGameRuleConfig.asset`은 폭풍 캐릭터용으로 남겼다. **폭풍 캐릭터가 생기기 전까지 Game에서 폭풍 게이지와 폭풍 게이지 바는 나오지 않는다.**

## Done

- `StormGaugeSettings`(데이터), `StormGaugeScale`(보정), `StormGauge`(순수 C# 런타임)
- `GameRuleConfig.stormGauge`, `GameRule.CreateStormGauge` / `ApplyStormJudgement` (채보 이펙트 피해 배율 그대로 적용)
- `GameplaySessionState`: 새 시작 시 생성, Resume 유지, 판정 직전 판정 시각까지 감소 적용, 재생 중 프레임마다 SongTimeMs로 감소
- `GameplayChartSessionController`: 마지막 판정 시각을 채보 길이로 전달
- EditMode 테스트 `StormGaugeTests` (12개)
- EditMode 전체 2026-12-09: 579개 중 574 통과. 실패 5개는 main 기준선의 기존 실패(빈 채보 1, 순서 의존 3, 노트 끌기 1)와 같음

## Next

- 폭풍 캐릭터(RequiredGaugeType = Storm) 만들기. 이름·초상화·소유 방식은 마스터 결정. Storm용 에셋은 12-14에 만듦
- [폭풍 게이지 바](storm-gauge-bar.md)는 구현했다. 실플레이로 배치와 동작을 확인한다.
- 2026-12-10 마스터 실플레이로 정상 동작 확인. main에 병합·커밋됨.
- 12-14 변경은 `e245596`에 커밋됨(push 전). EditMode 635개 중 634 통과, 의도된 빈 채보 1개 실패. 최신 두 제품 빌드와 실플레이는 미검증. `non` 복구 시 `CharacterAbilityStatsTests`의 시작 체력 기대값도 0으로 돌린다.

## Blockers

- 미확정 수치: 기준 길이 120초, 관성 반감기 800ms / k 0.5 / 상한 x3 (설계 문서 예시값), Great 관성 0
- 시간 감소분에는 채보 이펙트 피해 배율을 적용하지 않음 (판정이 없어서 모디파이어 인터페이스에 맞지 않음)

## 12-16 폭풍 캐릭터 (임시값)

코디네이터가 정한 임시값으로 폭풍 캐릭터를 넣었다. **이름·초상화·가격·구매 위치는 전부 임시**이고 마스터가 정하면 바꾼다.

- `Assets/Data/Characters/storm.asset`: characterId `storm`, 이름 Storm / STORM, 초상화는 non의 그림과 UV 재사용, 게이지는 `StormGameRuleConfig.asset` 그대로,
  스탯은 non과 같은 중립값 50/50/50, `purchasePrice: 5`. `CharacterCatalog.asset`에 둘째 항목으로 추가. 기본 소유는 non뿐이라 storm은 잠겨 있다.
- `CharacterDefinitionAsset.purchasePrice`(0이면 구매 불가), `LocalPlayerDataStore.TryPurchaseCharacter`(차감과 소유를 한 번에 저장), `AppRoot.TryPurchaseCharacter`.
- 구매 위치는 상점이 아니라 캐릭터 창이다. 12-15 결정이 "상점은 곡만"이라 상점 화면은 안 건드렸다.
  잠긴 캐릭터에서 Begin을 누르면 가격을 보여 주고, 한 번 더 누르면 기억 조각을 쓰고 해금한다. 그다음 Begin이 장착이다.
- 캐릭터 창 프리팹에 카드가 하나만 연결돼 있어(마스터가 손본 프리팹이라 빌더를 다시 돌리지 않았다) 임시로 Q/E가 캐릭터를 넘긴다.
- 테스트 1개 추가(`CharacterPurchaseSpendsAndGrantsTogetherAndNeverChargesTwice`). EditMode 704/705(의도된 1개), 플레이 스모크 통과.
- 미검증: 캐릭터 창에서 Q/E로 넘기기, 구매 문구가 `equipStatus` 칸에 들어가는지, 구매 뒤 장착하고 폭풍 게이지로 치기.
- 저장 형식은 그대로다(`ownedCharacterIds`에 추가). 프리팹·씬 변경 없음.
