---
owner: codex
status: review
branch: main
updated: 2026-12-14
---

# 곡·난이도별 최고 램프 저장

## Done

- 시작 기준은 로컬과 원격 main 55331a1. 진행 저장 v7에 bestLamp를 추가했다. 점수와 램프는 독립적으로 갱신한다. 저장 실패 시 기존 복제본 복구와 시도 ID 중복 방지를 사용한다.
- v1~6의 점수·랭크·클리어 이력은 보존한다. 과거의 게이지·판정 개수를 추정하지 않아 램프는 미표시로 시작한다. 재클리어해도 첫 보상을 다시 주지 않는다.
- 곡 선택은 최고 점수에 해당하는 랭크와 별도 최고 램프, 결과는 이번 램프를 표시한다. 기존 medal_0~4 순서는 Easy, Normal, Hard(특수 Hard와 Storm 포함), AM, PM이다. 실패·자동 플레이는 램프가 없다.
- 마스터 결정대로 Long Scratch의 성공한 시작·유지·종료는 P+로 통일했다. 시간 창과 Miss, 다시 잡기 규칙은 유지했다. 점수 비중은 P+ 100%, P 99%, Great 50%, Miss 0%다. 과거 점수는 재계산하지 않는다.
- 마스터 PC Unity 6000.3.15f1에서 직접 실행. 전체 EditMode 644개 중 643 통과, 실패 1개는 의도된 빈 채보 GameScene_WiresFullSongAndFlow. Logs/EffectBaselineResults/20261214-142343-9555c0ee/results.xml 참조.
- 이후 테스트 6건만 추가해 저장·Long Scratch·결과 화면 관련 54/54 통과. 두 씬의 메달 참조와 순서, 점수 비중 에셋 3개, Mid·End 경계를 포함한다. Logs/EffectBaselineResults/20261214-142742-lamp/results.xml 참조.

- PM 조건 변경(마스터 확정). 전부 P 이상이면 PM, Great가 섞인 무미스 완주는 AM이다. P 점수 비중은 99%로 유지한다. 기존 기록은 소급 재산정하지 않는다.
- 조건 변경 후 마스터 PC에서 Unity EditMode 관련 54/54 통과. 전부 P인 99% PM의 저장·재로드, P+/P 혼합, Great 포함 AM과 결과 문구를 확인했다. Logs/EffectBaselineResults/20261214-143044-lamp/results.xml 참조. 변경 후 전체 테스트는 미실행.

## Next

- 실플레이 화면 배치, Game·Chart 빌드는 미검증. 실제 사용자 저장 파일로 테스트하지 않았다. v7을 저장하면 v6까지만 지원하는 이전 빌드에서 열 수 없다.
- [SS+부터 A까지 랭크 기준](rank-grades.md)은 후속 작업에서 적용했다. 무미스 완주 시 게이지 클리어 보장은 별도 검증이 필요하다.
- Unity 전체 검사 중 기존 미커밋 NanumMyeongjo SDF.asset이 재직렬화됐다. 사용자의 기존 폰트 변경과 섞여 되돌리지 않았다. 커밋 시 별도 검토한다.

## Blockers

- 없음.
