---
owner: claude
status: review
branch: main
updated: 2026-12-16
---

# 곡 목록 표 창

모든 곡의 `SongData` 에셋을 Unity 에디터 창 하나에서 표로 보고 고친다. 메뉴는 `REmind/Music/Song Table`.

## Done

- `Assets/Editor/SongTableWindow.cs` 추가. `Assets/Data/Music` 아래의 SongData를 전부 읽어 곡마다 한 행으로 그린다(draft 포함, musicId 순).
- 고칠 수 있는 열: Title, Artist, Status, Season, Hidden, Unlock Hint, Buy(requiresPurchase), Price(purchasePrice, Buy가 꺼지면 회색),
  난이도 5개의 레벨(Number: 정수 `-`·1~20와 소수 0~9 드롭다운 / Text: 문자열).
- 읽기 전용: Music ID(누르면 에셋 선택. 저장 데이터가 이 값을 쓰므로 표에서는 못 고친다), 난이도 존재 여부,
  레벨 칸 아래의 제작자·BPM·Extra 이름(.rd에서 온 값).
- 값은 `SerializedObject`로 고치므로 Undo가 되고 Inspector와 같은 `[Min]`·`[Range]` 제한을 받는다.
- 카탈로그 흐름: 툴바의 `Save and Rebuild Catalog`가 에셋을 저장한 뒤 `MusicCatalogBuilder.Rebuild()`를 부른다.
  실패하면 창에 오류를 띄우고 `MusicCatalogPlayGuard.RecordFailure`로 기존 Play 차단 흐름에 맞춘다.
  버튼 없이 Ctrl+S로 저장해도 기존 `MusicCatalogAssetPostprocessor`가 재생성한다. 저장 전 행은 Music ID 앞에 `*`.
- 레벨 드롭다운은 `SongChartInfoDrawer`의 라벨과 `Popup`을 `internal`로 열어 같이 쓴다(중복 구현 없음).
- `Assets/Docs/MusicContent.md`에 메뉴 한 줄 추가.
- 검증(batch, 2026-12-16 12:31): EditMode 698/699. 실패 1개는 의도된 빈 채보. 컴파일 오류 없음.

## Next

- 미검증: 창을 실제로 열어 본 적이 없다. 열 너비·정렬, 드롭다운, 저장 버튼 뒤 카탈로그 반영, Undo를 눈으로 확인해야 한다.
- draft 곡은 카탈로그 재생성이 .rd를 읽지 않아 난이도 칸이 전부 `-`로 나온다(기존 재생성 규칙 그대로).
- 정렬(열 머리 클릭)과 여러 행 동시 수정은 넣지 않았다. 지금은 검색(Music ID·Title·Artist)만 있다.
- batch 실행 때 자동 재생성이 마스터의 미커밋 `super_ambulance/Extra.rd`를 반영해 `rmp/Extra.rmp.json`을 다시 썼다.

## Blockers

- 없음

## 바뀐 파일

- 새 파일: `Assets/Editor/SongTableWindow.cs`(.meta)
- 수정: `Assets/Editor/SongChartInfoDrawer.cs`(멤버 3개 private에서 internal), `Assets/Docs/MusicContent.md`
