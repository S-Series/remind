---
owner: claude
status: review
branch: main
updated: 2026-12-18
---

# SS+부터 A까지 랭크 기준 적용

임시 이미지를 추가 연결하지 않고 랭크 계산과 저장을 확장한다.

## Done

- 기본·DevelopmentHard·Storm에 [랭크 기준](../Assets/Docs/RhythmSystem.md)을 적용했다. 95% 미만은 기존 B·C·D다.
- 기존 저장 ID와 과거 최고 랭크를 유지한다. 새 최고 점수일 때 랭크를 갱신한다. 램프는 별도로 갱신한다.
- 텍스트에 +를 표기한다. 곡 선택과 결과 화면에서 해당 이미지가 없으면 숨긴다. 씬과 임시 이미지 연결은 변경하지 않았다.
- 마스터 PC Unity 6000.3.15f1 EditMode 선별 검사 72/72 통과. 경계값·저장·결과 표시·판정 검증 기록은 Logs/EffectBaselineResults/20261214-145014-rank/results.xml에 있다.

- 2026-12-17 claude: 마스터 지시로 SSS(99.75%)와 SSS+(100%)를 SS+ 위에 추가했다. 저장 ID는 SSS 11, SSSPlus 12다. 규칙 에셋 3개에 rankSSSPlus 1, rankSSS 0.9975를 넣었고 저장 검증 상한을 SSSPlus로 올렸다. 저장 버전은 그대로다. 선별 EditMode 77/77 통과(Logs/EffectBaselineResults/20261217-154853-sss/results.xml). 미커밋. 새 랭크 이미지는 없어 글자만 나온다.

- 2026-12-17 SSS·SSS+ 추가를 로컬 main에 커밋했다(78116e5, push 안 함).

## Next

- 정식 이미지가 준비되면 곡 선택과 결과 화면의 랭크 표시를 연결한다.

## Blockers

- 전체 EditMode 및 실제 플레이 화면은 이번 변경 후 미검증이다.
