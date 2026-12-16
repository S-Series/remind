---
owner: claude
status: review
branch: main
updated: 2026-12-16
---

# ChartMaker 채보별 음원 기억

`.rd`에 음원 경로가 없어서 다른 곡 채보를 열 때마다 음원을 직접 골라야 했다. 채보마다 마지막에 같이 쓴 음원을 ChartMaker 로컬 설정에 기억한다.

## 고른 방법과 이유

- 채보 경로와 음원 경로의 짝을 이 PC의 PlayerPrefs에만 저장한다(`REmind.ChartMaker.ChartAudio.<채보 전체 경로 소문자>`).
  `.rd`와 곡 데이터에는 아무것도 쓰지 않으므로 마스터 원칙(ChartMaker는 `.rd` 하나에만 의존, 12-15)과 부딪히지 않는다.
- 같은 폴더의 `audio.*` 자동 탐색은 넣지 않았다. 12-15 결정에서 "곡 폴더 음원 찾기"를 뺐고,
  `ChartMakerFileOpenTests.ManualChartOpenKeepsCurrentAudio`가 "채보 옆 파일은 영향이 없어야 한다"를 검사한다.

## Done

- `ChartMakerRecentFiles`(ChartFileDialog.cs): `AudioPathForChart`, `RememberAudioForChart` 추가.
  음원을 불러올 때마다(`RememberAudioPath`) 지금 채보와 짝으로 기억한다.
- `ChartToFile`: 저장할 때 지금 음원을 그 채보 경로와 짝으로 기억한다(Save As로 경로가 바뀌어도 따라간다).
- `FileToChart.TryLoadRememberedAudio(chartPath)`: 기억된 음원이 있고 파일이 있으며 지금 음원과 다르면 불러온다.
  기억이 없거나 파일이 사라졌으면 지금 음원을 그대로 두고 오류도 내지 않는다.
- 메뉴의 채보 열기(`ChartMakerTopMenuController`)가 위 함수를 부른다. 상태 줄에 `(loading its last music)`를 붙인다.
- 시작할 때: 마지막 채보의 기억된 음원을 먼저, 없으면 예전처럼 마지막 음원, 그것도 안 되면 선택 창.
- `TryLoadFromPath` 자체는 음원을 건드리지 않는다(기존 테스트 그대로 통과).
- 테스트 `ChartOpenCanLoadTheMusicRememberedForThatChart` 추가: 기억 없음, 파일 없음, 불러오기, 이미 불러옴, 다른 채보는 따로.
- `Assets/Docs/MusicContent.md` 갱신.
- 검증(batch, 2026-12-16 12:38): EditMode 699/700. 실패 1개는 의도된 빈 채보.

## Next

- 미검증: ChartMaker 실제 화면에서 채보 두 개를 번갈아 열어 음원이 따라 바뀌는지, 시작 복원, Save As 뒤 기억.
- 처음 한 번은 채보마다 음원을 골라야 한다(기억이 쌓이기 전). 기억은 PC마다 따로다.
- 음원 없이 채보 B를 열고 음원 A가 걸린 채 저장하면 B와 A가 짝으로 기억된다. 맞는 음원을 한 번 고르면 덮어쓴다.
- 채보 파일을 옮기거나 이름을 바꾸면 그 채보의 기억은 사라진다(경로가 열쇠).
- 테스트가 임시 폴더 채보를 저장하면 PlayerPrefs에 짝 항목이 남을 수 있다(동작 영향 없음).

## Blockers

- 없음

## 바뀐 파일

- `Assets/Scripts/ChartMaker/Infrastructure/ChartFileDialog.cs`, `Builder/FileToChart.cs`, `Builder/ChartToFile.cs`,
  `UI/ChartMakerTopMenuController.cs`, `Assets/Tests/EditMode/ChartMaker/ChartMakerFileOpenTests.cs`, `Assets/Docs/MusicContent.md`
