# Galaxy Disc

Unity의 표준 이미지 컴포넌트로 배치하는 5레이어 프리팹 두 종류입니다.
전체 묶음은 `Assets/Art/GalaxyDisc`에 있으며, `Prefabs`, `Shaders`, `Materials`, `Profiles`, `Editor`로 분류합니다.
원본 PNG 5장은 `Assets/Art/UI/GalleryUI`에 유지합니다.

## 사용

**`Prefabs/GalaxyDisc_UI.prefab`**은 기존 Canvas 아래에 드래그합니다. Root RectTransform의
크기·위치를 편집하고, 각 레이어의 **Image → Source Image**에서 새 Sprite로 교체합니다.
5개 Image는 Raycast Target이 꺼져 있고 Image.color·알파·CanvasGroup·RectMask2D를 따릅니다.

**`Prefabs/GalaxyDisc_Renderer.prefab`**은 씬에 드래그합니다. Root와 Border/Arc 부모 Transform으로
배치하고, 각 레이어의 **Sprite 자식 → SpriteRenderer → Sprite**를 바꿉니다.
SpriteRenderer.color·알파가 적용되고, Root SortingGroup과 자식 Sorting Order 0…4로 정렬합니다.

두 프리팹 안에는 **Camera, Volume, Canvas, MeshRenderer, MeshFilter가 없습니다.**
런타임 배치 관리자도 없습니다. Play 전에 저장한 Transform을 자동 초기화하지 않습니다.
기존 `Prefabs/GalaxyArc.prefab`은 참조를 깨지 않도록 같은 GUID의 SpriteRenderer 호환본으로 유지하며,
그 안의 옛 Preview Camera·Local Bloom·Quad도 제거했습니다.

## 새 투명 PNG

새 PNG를 Unity에서 **Sprite (2D and UI) / Single / Full Rect**로 가져온 뒤 위의 Sprite
필드만 교체합니다. 재질 텍스처를 다시 지정할 필요 없이 컴포넌트의 `_MainTex`와 알파를 읽습니다.
전체 디스크가 한 장에 들어 있는 단독 텍스처를 사용합니다. 현재 UV 회전은 텍스처 전체 중심을
기준으로 하므로 **Sprite Atlas 패킹·Multiple의 잘라낸 sub-rect는 지원하지 않습니다.**

UI는 Root Rect 크기에 맞춰집니다. Renderer는 Sprite의 해상도/PPU에 따라 크기가 달라질 수
있으므로 새 이미지의 PPU 또는 Sprite 자식 Transform을 조절합니다. 기존 1254×1254 / PPU 100
기준의 단위 보정이 Sprite 자식에 저장되어 있습니다.
현재 `orbit_gold_concentric_alpha_border.png`와 `alpha_01`…`alpha_04`의 RGBA 5장을 연결했습니다.
각 importer는 Single / Full Rect / PPU 100, 중심 Pivot (0.5, 0.5)이며 기존 설정을 유지했습니다.
모든 레이어는 같은 중심·평면을 공유하고, 이미지 픽셀과 기존 배치·효과 수치는 변경하지 않았습니다.

## Shader Graph와 재질

`Shaders/GalaxyDisc_Core.shadersubgraph`가 원본 선·회전·밝기 흐름·Gradient Noise 번짐을 공유합니다.
UI는 `Shaders/GalaxyDisc_UI.shadergraph`의 URP Canvas 타깃, Renderer는
`Shaders/GalaxyDisc_Renderer.shadergraph`의 URP Sprite Unlit 타깃을 사용합니다.
UI는 premultiplied 알파와 HDR Emission, Renderer는 가산 합성입니다.
`Materials/UI`, `Materials/Renderer`의 독립 재질에서 아래 값을 편집합니다.

- `Tint / Emission / Opacity`: 재질 색·발광·투명도. 컴포넌트 색과 알파도 곱해집니다.
- `Rotation Degrees Per Second`, `Light Flow Cycles Per Second / Strength / Phase`: 회전과 밝기 흐름.
- `Noise Strength` **0.22**, `Noise Scale` **80**, `Noise Speed` **0.03**, `Smear Width` **0.0025 UV**.
  Noise Strength 0이면 주변 번짐이 사라지고 원래 중심선이 남습니다.
- `Black Background Cutoff / Softness`: 검정 배경 RGB 소스 호환용 마스크. 현재 RGBA PNG의 알파도 함께 반영됩니다.

기존 Border의 크기 **7.25**, 다른 레이어 **6.6**의 비율을 보존했습니다.
UI Root 기본 크기 660px에서 Border는 현재 사용자 설정 **726px 상당, 비율 1.1**을 유지합니다.
Renderer의 레이어 부모 Transform은 기존 수치를 그대로 유지합니다.
발광 **1.3 / 2.2 / 1.9 / 2.05 / 1.8**, 회전 **0.2 / 0.65 / -0.5 / 0.4 / -0.8도/초**도 유지합니다.

## Test 씬과 Bloom

`Assets/Tests/Test.unity`에는 Renderer와 씬 차원의 **World Space 데모 Canvas**에 UI를 배치했습니다.
글로벌 Bloom Volume도 씬에만 있으며 프리팹에는 포함하지 않습니다. 기존 Main Camera·조명은
수정하지 않았습니다. Volume Profile은 기존 `Profiles/GalaxyArcLocalBloom.asset`을 재사용하지만
Local/Global 여부는 Profile이 아니라 씬의 Volume 컴포넌트가 결정합니다.

**Screen Space Overlay Canvas는 일반 카메라 Bloom 이후에 그려져 글로벌 Bloom이 기본적으로
적용되지 않습니다.** Bloom이 필요하면 Screen Space Camera 또는 World Space Canvas와
해당 URP 카메라의 Post Processing/Volume을 사용합니다. 셰이더 자체의 번짐은 Overlay에도 보입니다.
Bloom을 켜면 Sprite의 완전 투명한 빈 영역에도 주변 발광이 번져 보일 수 있습니다.

기존 HLSL, `Shaders/GalaxyArcNoise.shadergraph`, 옛 재질은 비교/참조용으로 보존했습니다.
`Editor/GalaxyArcBuilder.cs`는 이전 Quad 미리보기용 일회성 도구이며 새 프리팹 생성에 사용하지 않습니다.
[검증 기록](../../../Logs/GalaxyArc/ImagePrefabs/README.md)을 참고하세요.

[RGBA 이미지 교체 검증](../../../Logs/GalaxyArc/AlphaReconnect/README.md): 새 이미지 5장 연결 및 Full Rect 설정.

[동심원 세트 검증](../../../Logs/GalaxyArc/Concentric-20261015/README.md): concentric RGBA 5장 연결.
