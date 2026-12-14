---
owner: claude
status: review
branch: main
updated: 2026-12-14
---

# 화면 작은 정리 묶음 (F10, 즐겨찾기, 시작 키, 라벨, 중복 버튼)

마스터가 12-14에 고른 "작은 정리 묶음". 결정 원문은 [ui-flow-decisions.md](ui-flow-decisions.md).

## Done

- 설정 키를 F10 하나로 통일했다. 곡 선택의 O를 없애고 F10으로 바꿨고, Home과 일시정지에서도 F10이 설정창을 연다. 연주 중에는 받지 않는다(Esc로 멈춘 뒤 F10).
- F10은 레인 키로 지정할 수 없다. `GameSettings.SetLaneBinding`이 거부하고 설정창이 그 문구를 보여 준다. 저장 파일을 읽을 때는 다시 검사하지 않으므로 예전에 F10을 지정한 파일도 그대로 열린다.
- 곡 선택에 F(즐겨찾기 전환)와 Enter·숫자패드 Enter(선택한 곡 시작)를 붙였다. 기존 `ToggleFavorite`, `PlaySelectedSong`을 그대로 부른다.
- 곡 선택 오른쪽 위(설정 버튼 아래)에 "정렬 (R) 기본    필터 (T) 모두" 라벨을 추가했다(`sortFilterLabel`, 씬 오브젝트 `Sort Filter Label`). 정렬·필터의 Debug.Log 두 줄은 라벨이 대신하므로 지웠다.
- 곡 선택 설정 버튼 글자를 "설정  (F10)"으로 바꿨다(씬과 `SettingsPopupPrefabBuilder`).
- 중복 버튼은 지우지 않고 껐다. Home의 `Settings_Button`(OPTION 타일과 같은 팝업), Result의 `NEXT_Button`(MUSIC SELECT와 같은 동작). 코드의 `OpenSettings`, `Next`는 그대로다.
- 테스트: `GameSettingsTests.InvalidValues...`에 F10 거부 한 줄을 추가했다.

## Next

- 씬 세 개(Home, MusicSelect, Result)는 Unity 없이 글자로 고쳤다. Unity에서 열어 깨진 참조가 없는지, 라벨 위치가 괜찮은지 본다.
- 실플레이 확인: F10(Home, 곡 선택, 일시정지), F, Enter, 라벨 갱신, 설정창에서 F10을 레인 키로 지정하면 거부되는지.
- 곡 선택에서 분류 버튼을 마우스로 누른 직후 Enter를 누르면 그 버튼의 클릭과 곡 시작이 같이 일어날 수 있다. 확인 필요.
- Home 아랫줄에서 Settings가 빠져 REMIND에서 아래로 갈 곳이 없다. 배치를 다시 잡을 때 맞춘다.
- `ResultSceneLayoutBuilder`를 다시 돌리면 NEXT 버튼이 켜진 채로 다시 만들어진다. 버튼을 실제로 뺄지는 결과 화면 배치를 정할 때 결정한다.
- [ScreenFlow.md](../Assets/Docs/ScreenFlow.md)의 "현재" 표기(O 키, 라벨 없음, Option·Settings 중복, F·Enter 제안)는 고치지 않았다. 이 변경이 커밋되면 갱신한다.
- Tab, Backspace를 예약 키에 넣을지는 그 키들이 확정된 뒤에 정한다.

## Blockers

- 미검증: Unity 컴파일, EditMode, 빌드, 실플레이.
