---
owner: claude
status: done
branch: main
updated: 2026-12-10
---

# 폭풍 게이지 (HealthGaugeType.Storm)

라이프 게이지 자리를 폭풍 게이지로 바꾸는 규칙. 시작 100, 채보 시간에 따라 감소, 판정별 증감, Miss 관성, 곡 끝에 0보다 크면 클리어.

## 보정식

기준 채보: 노트 1000개, 길이 120초 (`StormGaugeSettings`에서 조절).

- 노트 배율 = 1000 / 노트 수 → 판정 증감, Miss -0.9, 저체력 Miss -0.5에 곱한다. 전부 Perfect일 때 얻는 총량이 채보와 무관하게 같고, Miss 하나가 채보에서 차지하는 비중도 같다.
- 길이 배율 = 120초 / 채보 길이(마지막 판정 시각) → 초당 감소 0.15에 곱한다. 곡 전체에서 빠지는 총량이 같다.
- 관성 반감기 = 800ms × (노트 배율 / 길이 배율) = 평균 노트 간격 비율. "짧은 시간에 여러 번"을 노트 개수 기준으로 같게 맞춘다.
- 두 배율 모두 0.25~4로 제한 (아주 짧거나 성긴 채보 보호).
- 체력 35 이하 판단은 배율 없이 절대값.
- 2026-12-10 마스터 지시: 감소·증감 수치를 모두 10%로 낮춤 (초당 감소 0.15, P+ 0.25, P 0.2, Great 0.1, Miss -0.9, 저체력 Miss -0.5). 관성 값(반감기 800ms, k 0.5, 상한 x3)과 기준값(시작 100, 저체력 35, 노트 1000, 120초)은 그대로. 코드 기본값과 `DefaultGameRuleConfig.asset`에 반영, Unity 미실행.

## Done

- `StormGaugeSettings`(데이터), `StormGaugeScale`(보정), `StormGauge`(순수 C# 런타임)
- `GameRuleConfig.stormGauge`, `GameRule.CreateStormGauge` / `ApplyStormJudgement` (채보 이펙트 피해 배율 그대로 적용)
- `GameplaySessionState`: 새 시작 시 생성, Resume 유지, 판정 직전 판정 시각까지 감소 적용, 재생 중 프레임마다 SongTimeMs로 감소
- `GameplayChartSessionController`: 마지막 판정 시각을 채보 길이로 전달
- EditMode 테스트 `StormGaugeTests` (12개)
- EditMode 전체 2026-12-09: 579개 중 574 통과. 실패 5개는 main 기준선의 기존 실패(빈 채보 1, 순서 의존 3, 노트 끌기 1)와 같음

## Next

- 폭풍 캐릭터(RequiredGaugeType = Storm)와 Storm용 GameRuleConfig 에셋 만들기
- 게임 화면 게이지 표시 (현재 Health 숫자만 바뀜)
- 2026-12-10 마스터 실플레이로 정상 동작 확인. main에 병합·커밋됨.
- 수치 재튜닝: 10% 값은 사실상 실패가 나지 않는다(시간 감소 총 18, Miss 약 110회). 마스터 결정 대기.

## Blockers

- 미확정 수치: 기준 길이 120초, 관성 반감기 800ms / k 0.5 / 상한 x3 (설계 문서 예시값), Great 관성 0
- 시간 감소분에는 채보 이펙트 피해 배율을 적용하지 않음 (판정이 없어서 모디파이어 인터페이스에 맞지 않음)
