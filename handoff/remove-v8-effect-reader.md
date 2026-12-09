---
owner: claude        # claude | codex | gemini | human
status: review       # todo | in-progress | blocked | review | done
branch: agent/claude-remove-v8-effect-reader
updated: 2026-12-09
---

# v8 paired Effect 파일 리더 삭제

마지막 남은 구형 리더(v8 paired Effect JSON)를 지우고, 이에 기대던 저장 / .bak 복구 테스트를 현재 포맷(v1)으로 옮긴다.

## Done

- `ChartFileCodec`: 형식 v8 허용, `events`/`hasEffectParameters`/`effectDefinitions` DTO 필드 삭제. v1~v3만 읽는다.
- `ChartFile.HasEffectParameterFile` 삭제.
- `ChartEffectFileStore`: sidecar 전용 코드(`GetParameterPath`, `SerializeParameters`, `ApplyParameters`, 소유권 검사, 첫 저장 롤백) 삭제. `Save(path, chartText)`로 인자 하나 줄임. 단일 `.rd` + `.rd.bak` 동작은 그대로.
- `ChartMakerRuntimePackageExporter.Export`: `effectParameterJson` 인자 삭제. 호출부 3곳(ChartToFile, MusicCatalogBuilder, RuntimePackageAssetBuilder) 수정.
- `FileToChart.LoadText`의 v8 거부 분기, Effect 패널의 sidecar 안내 문구 정리.
- `REmindBaselineChecks`의 v8 의존 테스트 9개를 v1 `.rd`로 이전(어설션 약화 없음). 테스트 이름은 기준선 비교를 위해 유지.
- 문서: ChartFormat 18.1, MIGRATION, EffectGimmickHandoff 갱신.
- EditMode 전체 실행: 567개 중 562 통과, 5 실패. 5개 모두 W1Baseline의 기존 알려진 실패. 새 실패 없음.

## Next

- 마스터 검토 후 커밋.
- 선택: 테스트 이름의 `EffectPair_`, `ProtectsOtherSidecar`를 v1 의미에 맞게 바꿀지 결정.

## Blockers

- 없음. Game/ChartMaker 빌드와 ChartMaker 수동 저장·열기는 미검증.
