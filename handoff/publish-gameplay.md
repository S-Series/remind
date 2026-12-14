---
owner: codex
status: review
branch: main
updated: 2026-12-14
---

# 기능별 커밋과 원격 반영

마스터 요청으로 기능별 커밋 후 origin/main에 반영한다.

## Done

- 55331a1에서 로컬과 origin/main이 같음을 확인했다. 마스터 요청으로 기능별 커밋을 나눴다.
- Long Scratch P+ 3d33a10, 점수 비중 fab432d, 램프 저장 3d45f23, 램프 표시 6305f59, 랭크 3d2311b.
- 화면 설계 8faf44f, 한 판 현황 ccd295e, 공동 기록 43c0408. 이 문서와 현재 상태 갱신은 별도 커밋이다.
- 마스터 PC Unity 6000.3.15f1에서 저장·인벤토리·규칙·롱 판정·결과 표시 EditMode 106/106 통과. Logs/EffectBaselineResults/20261214-150156-prepush/results.xml 참조.

## Next

- 실플레이와 전체 EditMode 재실행, 두 제품 빌드 검수.

## Blockers

- 기존 변경과 Unity 재직렬화가 섞인 NanumMyeongjo SDF.asset은 커밋에서 제외했다. 실플레이와 최신 빌드는 미검증이다.
