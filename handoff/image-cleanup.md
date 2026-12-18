---
owner: claude
status: review
branch: main
updated: 2026-12-15
---

# 이미지 에셋 정리안

담당: claude · UI 파이프라인. 마스터 지시(12-15): "이미지들이 안 쓰는 요소가 너무 많아서 정신사납다. 폴더별로 쭉 정리하자." 마스터가 "추천대로"를 골라 12-15에 실행했다. 아래 조사 결과는 실행 전 상태다. 실행 내용은 맨 아래 "실행 결과"에 있다.

## 조사 방법

- 대상: `Assets` 아래 이미지 378개(119.8MB). png, jpg, psd.
- "쓰임" 기준: 빌드 씬 6개와 `ChartMaker.unity`, `TestPlay.unity`, `Resources`, ProjectSettings, 코드에 적힌 `"Assets/..."` 경로에서 GUID 참조를 따라가 닿는 것. 프리팹, 머티리얼, 애니메이션, ScriptableObject를 거친 참조도 포함한다.
- 코드가 폴더 경로로 읽는 곳(`Assets/Art/UI/CharacterUI/`, GalleryUI, CelestialDigits 등)은 폴더 전체를 쓰는 것으로 쳤다.
- Addressables는 쓰지 않는다. `Resources.Load`는 ChartMaker 한 곳뿐이다.
- 한계: Unity를 띄워 확인한 것이 아니라 파일의 GUID를 글자로 따라간 결과다. 이름 뒤 `*`는 같은 이름의 문자열이 코드에 있어서 지우기 전에 한 번 더 봐야 하는 것이다.

## 결과: 미사용 209개, 68.3MB

| 폴더 | 쓰임 | 미사용 | 미사용 MB |
| --- | --- | --- | --- |
| `Art/Frame` | 0 | 9 | 0.4 |
| `Art/PSD` | 1 | 6 | 19.6 |
| `Art/Sprites` | 10 | 9 | 3.3 |
| `Art/Sprites/BG` | 3 | 2 | 5.3 |
| `Art/Sprites/New Notes` | 0 | 1 | 0.0 |
| `Art/UI/CommonUI` | 15 | 17 | 12.1 |
| `Art/UI/CompassLayers` | 1 | 6 | 0.8 |
| `Art/UI/GamePlayUI/CelestialPanelA` | 0 | 10 | 4.7 |
| `Art/UI/GamePlayUI/CelestialPanelB` | 0 | 7 | 3.0 |
| `Art/UI/HomeUI` | 9 | 22 | 1.1 |
| `Art/UI/MusicSelectUI` | 7 | 20 | 8.4 |
| `Art/UI/ReMindUI` | 13 | 31 | 1.4 |
| `Art/UI/ResultUI` | 1 | 29 | 5.7 |
| `Art/UI/SettingsUI` | 5 | 33 | 2.3 |
| `Art/icon` | 8 | 5 | 0.3 |
| `CelestialFrameV3/Textures` | 1 | 2 | 0.0 |

미사용이 하나도 없는 폴더: `Art/UI/CharacterUI`(25), `Art/UI/GalleryUI`(41), `Art/Sprites/Notes`(7), `Art/UI/CommonUI/CelestialDigits`, 곡 재킷(`Data/Music/*`).

## 폴더별 미사용 목록

### `Assets/Art/Frame` (9개)

`rank_a_border_200.png`, `rank_a_plus_border_200.png`, `rank_aa_border_200.png`, `rank_aa_plus_border_200.png`, `rank_b_border_200.png`, `rank_c_border_200.png`, `rank_d_border_200.png`, `rank_s_border_200.png`, `rank_s_plus_border_200.png`

### `Assets/Art/PSD` (6개)

`Air_Preview.psd`, `Hold_Scratch.psd`, `Hold_Tap.psd`, `Note_Scratch.psd`, `Note_Tap.psd`, `Special.psd`

### `Assets/Art/Sprites` (9개)

`Frame.png`*, `GameNotes.png`, `Long Cap.png`, `Scratch.png`*, `exec-23a455a5-c035-46fe-b70e-8b97f478ed0d.png`, `exec-408ffda4-d1e9-4494-a3bd-e773681999ed.png`, `shards.png`, `testBG.jpg`, `utils.png`

### `Assets/Art/Sprites/BG` (2개)

`743bb163-7a33-46f2-88f6-e5ac0fae2bfe.png`, `d17509a3-4ff3-4f32-8d15-0b138986b95c.png`

### `Assets/Art/Sprites/New Notes` (1개)

`Shadow.png`*

### `Assets/Art/UI/CommonUI` (17개)

`Eraser.png`, `badge_crescent.png`, `badge_shield.png`, `badge_star.png`, `button_small.png`, `download.png`, `frame_background_filled.png`, `frame_outer.png`, `frame_portrait_ring.png`, `frame_small_ring.png`, `line_right_orbit.png`, `nav_option_astrolabe.png`, `ornament_four_point.png`, `ornament_small_crescent.png`, `record_groove_arc_right.png`, `slot_header.png`, `slot_secondary.png`

### `Assets/Art/UI/CompassLayers` (6개)

`gem_center.png`, `gem_diagonal_x.png`, `gem_horizontal.png`, `orbit_ascending.png`, `orbit_descending.png`, `orbit_halo.png`

### `Assets/Art/UI/GamePlayUI/CelestialPanelA` (10개)

`button_idle.png`, `button_selected.png`, `frame_outer.png`, `line_orbit_arc.png`, `line_star_divider.png`, `orbit_artwork.png`, `ornament_crescent.png`, `ornament_star.png`*, `slot_header.png`, `slot_secondary.png`

### `Assets/Art/UI/GamePlayUI/CelestialPanelB` (7개)

`button_idle.png`, `frame_outer.png`, `line_orbit_dots.png`, `line_star_chain.png`, `ornament_crescent.png`, `slot_header.png`, `slot_secondary.png`

### `Assets/Art/UI/HomeUI` (22개)

`album_disc_frame.png`, `album_square_frame.png`, `arc_segment.png`, `circle_button_frame.png`, `circle_ring.png`, `corner_top_left.png`, `glass_panel.png`, `hairline_vertical.png`, `horizontal_diamond_rule.png`, `marker_diamond.png`, `marker_pin.png`, `now_playing_panel.png`, `player_collapse_button.png`, `player_collapse_chevron.png`, `player_next.png`, `player_pause.png`, `player_play.png`, `player_previous.png`, `star_four_point.png`, `status_day_sun.png`, `status_weather_clear.png`, `vertical_pin_rule.png`

### `Assets/Art/UI/MusicSelectUI` (20개)

`DifficultyRing.png`, `Favorite_Off_Placeholder.png`, `Favorite_On_Placeholder.png`, `Rank_S_Placeholder.png`, `butterfly.png`, `compass_rose.png`, `difficulty_ring.png`, `favorite_star.png`, `hairline.png`, `photo_caption_rule.png`, `play_chevron.png`, `polaroid_frame.png`, `score_panel.png`, `selected_song_row.png`, `shortcut_keycap.png`, `song_list_panel.png`, `sparkle.png`, `tab_underline.png`, `thumbnail_frame.png`, `vertical_glint_rule.png`

### `Assets/Art/UI/ReMindUI` (31개)

`button_circle_back.png`, `button_circle_close.png`, `button_circle_pause.png`, `button_circle_play.png`, `button_circle_settings.png`, `button_play_ornate.png`, `button_primary_normal.png`, `difficulty_disabled.png`, `difficulty_normal.png`, `difficulty_pressed.png`, `difficulty_selected.png`, `divider_celestial.png`, `favorite_off.png`, `favorite_on.png`, `icon_back.png`, `icon_close.png`, `icon_settings.png`, `jacket_frame.png`, `ornament_compass.png`, `page_dot_selected.png`, `progress_fill.png`*, `progress_ornate_reference.png`, `progress_track.png`*, `song_slot_disabled.png`, `song_slot_hover.png`, `song_slot_normal.png`, `song_slot_selected.png`, `toggle_off.png`, `toggle_on.png`, `toggle_star_off.png`, `toggle_star_on.png`

### `Assets/Art/UI/ResultUI` (29개)

`accuracy_fill.png`, `accuracy_track.png`, `combo_accuracy_panel.png`, `diamond_marker.png`, `difficulty_selected_chip.png`, `empty_glass_panel.png`, `horizontal_silver_rule.png`, `jacket_frame.png`, `judgement_panel.png`, `memory_flower.png`, `memory_story_strip.png`, `music_select_button_frame.png`, `music_select_list.png`, `new_record_underline.png`, `next_button_frame.png`, `panel_corner_bracket.png`, `pin_marker.png`, `rank_orbit_gold.png`, `rank_s_glyph.png`, `rank_s_orbit.png`, `retry_arrow.png`, `retry_button_frame.png`, `reward_butterfly.png`, `reward_crystal.png`, `reward_item_frame.png`, `score_panel.png`, `small_sparkle.png`, `song_header_panel.png`, `star_flare.png`*

### `Assets/Art/UI/SettingsUI` (33개)

`cancel_x.png`, `corner_top_right.png`, `diamond_marker.png`, `dropdown_chevron.png`, `dropdown_field.png`, `footer_button_primary.png`, `help_question.png`, `hit_sound_group.png`, `hit_sound_selected.png`, `horizontal_divider.png`, `pin_dot.png`, `reset_arrow.png`, `right_art_frame.png`, `section_audio_wave.png`, `settings_window_frame.png`, `sidebar_accessibility.png`, `sidebar_audio.png`, `sidebar_controls.png`, `sidebar_general.png`, `sidebar_graphics.png`, `sidebar_language.png`, `sidebar_panel.png`, `sidebar_rhythm.png`, `sidebar_selected_tab.png`*, `sidebar_story.png`*, `slider_fill.png`, `slider_track.png`, `speaker_volume.png`, `star_glint.png`, `title_underline.png`, `toggle_off.png`, `toggle_on.png`, `vertical_divider.png`

### `Assets/Art/icon` (5개)

`Luminous.png`, `rank_a_plus_glyph_200.png`, `rank_aa_glyph_200.png`, `rank_aa_plus_glyph_200.png`, `rank_s_plus_glyph_200.png`

### `Assets/CelestialFrameV3/Textures` (2개)

`GoldMetallicSmoothness.png`, `StarGlow.png`

## 눈에 띄는 것

- **보류 중인 신규 랭크 이미지 13개**: `Art/Frame`의 `rank_*_border_200.png` 9개와 `Art/icon`의 `rank_*_glyph_200.png` 4개. 12-14에 "신규 랭크 이미지는 보류"로 정한 것이라 미사용이 정상이다. 남기기를 추천한다.
- **PSD 원본 6개(19.6MB)**: `Art/PSD`의 노트 원본. 게임은 쓰지 않는다. 미사용 용량의 약 29%%다.
- **내용이 같은 파일**: `Sprites/Long Cap.png`(미사용) = `Sprites/Long.png`(쓰임), `Sprites/Scratch.png`(미사용) = `Sprites/Tap.png`(쓰임).
- **이름이 임시인 파일**: `Sprites/exec-*.png` 2개, `Sprites/BG`의 UUID 이름 2개(5.3MB), `testBG.jpg`.
- `CelestialFrameV3/Textures`의 2개는 안 쓰는 머티리얼만 참조한다. 그 폴더(이미지 외 에셋 포함) 정리는 이번 범위 밖이다.
- `Art/TransitionFX`에는 `ray_dotted.png` 한 장만 남아 있다(캐릭터 창이 씀).

## 폴더 구조 제안

지금: `Art/Frame`, `Art/icon`, `Art/PSD`, `Art/Sprites`(루트에 노트·배경·임시 파일이 섞임, `BG`, `Notes`, `New Notes`), `Art/UI/<화면>UI`, `Art/TransitionFX`(뼈대만).

제안(이동은 `.meta`와 함께 해서 GUID 참조를 지킨다. 코드가 경로로 읽는 폴더는 옮기지 않는다):

| 지금 | 제안 | 이유 |
| --- | --- | --- |
| `Art/UI/<화면>UI/` | 그대로 | 화면별 구조가 이미 맞다. 미사용만 지운다 |
| `Art/Frame/`, `Art/icon/`의 랭크 이미지 | `Art/UI/Rank/` | 랭크 테두리와 글자가 두 폴더에 흩어져 있다 |
| `Art/icon/`의 나머지 | `Art/UI/CommonUI/` 또는 그대로 | 쓰는 8개가 무엇인지 보고 정한다 |
| `Art/Sprites/` 루트의 노트 이미지, `New Notes/` | `Art/Sprites/Notes/` | 노트가 세 군데에 있다 |
| `Art/Sprites/BG/`와 루트의 배경 | `Art/Backgrounds/` | 배경은 스프라이트 시트가 아니다 |
| `Art/TransitionFX/.../ray_dotted.png` | `Art/UI/CharacterUI/` | 전환 폴더가 이 한 장 때문에 남아 있다. 코드가 경로로 읽지 않아 옮겨도 된다 |
| `Art/PSD/` | 삭제(git에 남음) 또는 저장소 밖 보관 | Unity가 읽을 필요가 없는 원본이다 |

## 실행 결과 (12-15, 마스터 선택: 추천안)

- 삭제: 미사용 이미지 **194개(약 67.9MB)**와 그 `.meta`. 이유는 어디서도 참조하지 않아서다(위 조사 방법).
- 남긴 미사용 15개
  - 보류 중인 신규 랭크 이미지 13개
  - `CelestialFrameV3/Textures`의 `StarGlow.png`, `GoldMetallicSmoothness.png`. 지웠다가 되돌렸다. 게임은 안 쓰지만 같은 폴더의 머티리얼 2개가 참조하고 있어서, 지우면 그 머티리얼이 깨진다. 이 폴더는 통째로 따로 정한다.
- `*` 표시 12개 확인: 모두 삭제해도 됐다. `CharacterOverlayPrefabBuilder`와 `GallerySceneLayoutBuilder`는 각각 `CharacterUI`, `GalleryUI` 폴더의 같은 이름 파일을 읽고, 나머지는 오브젝트 이름이다.
- 이동(25개, `git mv`로 `.meta`와 함께 옮겨 GUID 유지)
  - 랭크 18개: `Art/Frame`, `Art/icon` → `Art/UI/Rank`
  - 배경 4개: `Art/Sprites/BG`의 3개와 `Art/Sprites/BackGround.jpg` → `Art/Backgrounds`
  - 노트 2개: `Art/Sprites/Tap.png`, `Long.png` → `Art/Sprites/Notes`
  - `ray_dotted.png` → `Art/UI/CharacterUI`
- 없어진 폴더: `Art/Frame`, `Art/Sprites/BG`, `Art/Sprites/New Notes`, `Art/TransitionFX`, `Art/UI/GamePlayUI/CelestialPanelA`·`B`.
- 경로를 고친 코드: `ResultSceneDataBinder`(랭크 글자 경로를 `Art/UI/Rank`로), `GallerySceneLayoutBuilder`와 `ResultSceneLayoutBuilder`(배경 경로. 원래 적혀 있던 `Art/Sprites/AI Generated/HomeBackground.png`는 없는 경로였다). `Art/UI/ResultUI/README.md`의 랭크 경로도 고쳤다.
- 손대지 않은 것: `Art/icon`의 나머지(`Astral`, `Selenite`, `medal.psd`), `Art/PSD`에 남은 1개, 폴더별 `README.md`(지운 이미지 이름이 표에 남아 있을 수 있다).

## Done

- 조사와 실행이 끝났다. 내용은 위 "실행 결과"에 있다.

## 검증

- 참조 재분석: 이미지 182개 중 쓰임 169개(실행 전과 같음), 미사용은 랭크 보류분 13개뿐(머티리얼이 참조하는 2개는 쓰임 사슬 밖).
- 끊어진 참조 검사: 삭제한 파일의 GUID를 가리키는 씬·프리팹·머티리얼·에셋 0개.
- EditMode 전체: 12-15 11:47, 674개 중 673 통과. 실패 1개는 의도된 빈 채보. 누락 경고 0.
- 검증 완료(12-15 마스터 실플레이): 화면마다 분홍색·빈 이미지 없음. Build Profiles 창의 Game 빌드도 확인했다.

## Next

- 마스터 확인: 각 화면에서 분홍색이나 빈 이미지가 없는지.
- `CelestialFrameV3` 폴더와 `Art/PSD`·`Art/icon`의 나머지, 폴더별 README 정리는 원하면 이어서 한다.
- 커밋은 전환 연출 삭제와 따로 한다. 두 작업은 건드린 파일이 겹치지 않는다(겹치는 것은 `handoff/work-log.md` 하나). 전환 삭제가 남긴 `Art/TransitionFX` 뼈대와 `ray_dotted.png` 이동은 이 정리 쪽에 넣는다.

## Blockers

- 없음. 마스터 지시로 12-15에 커밋했다(`chore: remove unused images and regroup art folders`), push 안 함.
