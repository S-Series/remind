---
owner: claude
status: review
branch: main
updated: 2026-12-14
---

# Normal 게이지 노트 수 보정

Normal 게이지만 노트 수 보정이 없어서 노트 70개 미만 채보는 클리어할 수 없고, 노트가 많은 채보는 너무 쉽게 클리어됐다. 판정별 증감을 노트 수로 보정한다.

## 보정식

12-14부터 보정용 노트 수는 `JudgementWeightTotal`을 반올림한 값이다. 아래 예시는 틱이 없는 채보 기준이다.

- 배율 = `healthDeltaReferenceNoteCount / 채보 노트 수`. `healthDelta`의 네 값(Perfect+, Perfect, Great, Miss) 모두에 곱한다. 폭풍 게이지의 노트 배율과 같은 방식.
- 기본 에셋(`DefaultGameRuleConfig.asset`) 기준 노트 수 = 200. 저장된 값 +1 / -10은 "노트 200개 채보에서의 값"이 된다.
  - 전부 맞히면 어떤 채보든 총 +200 (게이지 2번 채울 양).
  - Miss 하나 = 맞힌 노트 10개 분량. 노트 1000개 채보에서는 +0.2 / -2.
  - 고르게 칠 때 Miss 비율 약 5.9% 이하면 클리어 (식: (1 - 70/200) / 11).
- 배율 상하한 없음. 상한을 두면 아주 짧은 채보가 다시 클리어 불가가 된다 (상한 4면 노트 18개 미만).
- 기준 노트 수 0 = 보정 없음(기존 동작). 새로 만든 GameRuleConfig와 Hard 개발 에셋은 0이라 그대로다.
- Special Hard와 폭풍은 자체 보정을 쓰므로 이 값을 무시한다.

## Done

- `GameRuleConfig.healthDeltaReferenceNoteCount`, `GetHealthDeltaScale`
- `GameRule.ApplyHealthDelta(double, ..., judgementCount)`: 보정이 켜지면 소수 증감 경로 사용 (채보 이펙트 피해 배율 그대로 적용)
- `CharacterGaugeRuleSnapshot.HealthDeltaReferenceNoteCount`
- `DefaultGameRuleConfig.asset`: 기준 노트 수 200
- EditMode 테스트 `NormalGaugeNoteScaleTests` (12개)
- EditMode 전체 2026-12-09: 606개 중 605 통과. 실패 1개는 의도된 빈 채보(`GameScene_WiresFullSongAndFlow`)
- 초기 테스트는 `b25dee3`에 커밋됐다. 12-14 틱 가중치 테스트 추가분은 `e245596`에 커밋됐다.
- `Assets/Docs/ARCHITECTURE.md` 한 줄

## Next

- main에 병합됨(2026-12-09). 미검증: 실제 플레이 체감
- `GameRule.GetHealthDelta(int)`는 보정 전 값을 돌려준다. 플레이 경로는 `ApplyHealthDelta(double, ..., judgementCount)`만 쓴다.

## Blockers

- Claude가 임의로 정한 값: 기준 노트 수 200, 상하한 없음. 마스터 검토 필요.
- 기존 로컬 클리어 기록은 옛 규칙으로 얻은 것이라 새 규칙의 클리어와 의미가 다르다. 기록 변환은 하지 않았다.
