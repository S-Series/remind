---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# rmp 재생성 실패 처리와 빌드 전 자동 재생성

rmp 형식은 그대로 두고, 낡은 rmp가 조용히 빌드에 들어가는 두 경로를 막는다(마스터 선택: 추천안). `.rd.bak`은 유지한다.

## Done

- `Assets/Editor/MusicCatalogBuilder.cs`
  - `MusicCatalogBuildPreprocessor`(`IPreprocessBuildWithReport`) 추가. 메뉴 빌드든 Build Profiles 창 빌드든 Game 빌드 직전에 `Rebuild()`를 부른다. 실패하면 `BuildFailedException`으로 빌드를 멈춘다.
  - 건너뛰는 것은 활성 Build Profile의 define에 `REMIND_CHARTMAKER`가 있을 때뿐이다. 프로필이 없는 빌드는 Game으로 보고 재생성한다.
  - 파일을 가져올 때의 자동 재생성이 실패하면 예외 로그 뒤에 "Music catalog rebuild FAILED" 오류를 따로 남긴다. 카탈로그와 rmp가 이전 내용이라는 것과 고치는 방법을 적었다.
- `Assets/Editor/RuntimeProductBuilds.cs`: `BuildGame()`의 `Rebuild()` 직접 호출 삭제. 이유: 전처리기가 같은 일을 하므로 두 번 돌게 된다.
- `Assets/Docs/MusicContent.md`: 위 동작 반영.

## 검증 (2026-12-15 12:00경, 마스터 PC batchmode, 이 변경이 든 작업 폴더)

- EditMode 674개 중 673 통과. 실패 1개는 의도된 빈 채보.
- `BuildGame` 성공. 로그에서 빌드 전처리 단계 안에 "Music catalog rebuilt: 5 songs." 확인.
- `BuildChartMaker` 성공. 재생성 로그 없음(건너뜀 확인).
- 깨진 `data.json`을 든 임시 곡 폴더를 넣고 `BuildGame`: `BuildFailedException: Music catalog rebuild failed ... Invalid song JSON.`으로 빌드 실패, 종료 코드 1. 임시 폴더는 지웠다.

## Next

- 검증 완료(12-15 마스터 실플레이): Build Profiles 창에서 직접 누른 Game 빌드에서 rmp가 다시 만들어진다.
- 미검증: 에디터를 켠 채 깨진 채보를 가져왔을 때 Console의 "FAILED" 오류 문구(batchmode에서는 이 경로가 돌지 않았다).
- 2026-12-15 후속: 가져오기 재생성이 실패한 상태에서 에디터 Play를 누르면 `MusicCatalogPlayGuard`(같은 파일)가 "Music catalog is out of date" 창을 띄운다. 기본 버튼은 Cancel Play, 다른 버튼은 Play anyway. Console에도 "OUT OF DATE" 오류를 남긴다.
  - 실패 기록은 `SessionState`에 둔다. 재생성이 성공하면(파일을 고쳐 자동 재생성되거나 메뉴 실행) 지워진다. **에디터를 다시 켜면 기록이 사라져 묻지 않는다.**
  - 활성 씬이 `ChartMaker`, `TestPlay`이면 묻지 않는다(카탈로그를 쓰지 않음). batchmode는 창 없이 오류만 남긴다.
  - Play 진입 중에 재생성을 다시 시도하지는 않는다. 이유: 그 시점의 에셋 쓰기·임포트를 피하려고.
  - 검증: 컴파일과 플레이 스모크 통과(실패 기록이 없을 때 방해하지 않음). **창이 실제로 뜨고 Play가 취소되는지는 미검증**(에디터를 켠 채 깨진 채보를 가져와야 한다).

## Blockers

- 없음. 마스터 지시로 커밋(23b171d), push 안 함. Play 가드 후속은 미커밋.
