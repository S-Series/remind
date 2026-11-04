# 천구 프레임 v3 — Unity URP 패키지

두꺼운 평면 금빛 띠 하나, 안쪽 얇은 고리 두 개, 바깥쪽 중간 굵기 고리 하나와 얇은 고리 하나로 구성된 천구 프레임입니다. 각 고리는 독립적으로 천천히 회전합니다. 중앙은 비어 있으며, 참고 미리보기의 `S`는 구도 확인용입니다.

## 바로 사용하기

1. `Deliverables/v3/CelestialFrameV3_URP.unitypackage`를 Unity에서 열고 **Import**합니다.
2. `Assets/CelestialFrameV3/Prefabs/CelestialFrameV3_ReadyURP.prefab`을 씬에 배치합니다.
3. 카메라를 프레임 정면에 두고 **Play**합니다. 프리팹에 포함된 컴포넌트가 게임 카메라의 HDR 및 Post Processing을 켭니다.

정면은 Unity의 **-Z 방향에서 +Z 방향을 바라보는 방향**입니다. 중심은 원점, 세로 방향은 Y입니다. 기본 지름은 약 3.2 Unity 단위이며, 프리팹 전체의 Scale로 크기를 조절할 수 있습니다.

완성된 조명·카메라 예시는 `Assets/CelestialFrameV3/CelestialFrameV3_DemoURP.unity`를 열면 볼 수 있습니다. 기존 v1/v2와 다른 폴더 및 컴포넌트 이름을 사용합니다. 기존 프리팹 대신 v3 프리팹을 배치하세요.

Blender 설치는 필요하지 않습니다. 패키지 안에 FBX 모델, 재질, 텍스처, 셰이더, 프리팹 및 애니메이션이 들어 있습니다.

## 금속과 Glow

- **금속:** 전용 `Celestial Frame V3/Studio Metal` 셰이더, HDR 스튜디오 반사 Cubemap, 금속·매끄러움 텍스처와 미세한 브러시 Normal을 포함합니다. 씬에 별도 반사 프로브를 만들지 않아도 금빛 반사가 보이도록 구성했습니다. 셰이더의 기본 반사와 광원은 내장된 스튜디오 설정을 사용합니다.
- **별빛:** 상단·하단의 별과 작은 광점에 부드러운 Additive Glow 텍스처를 적용했습니다. 이 부분은 Bloom이 꺼져 있어도 부드럽게 보입니다.
- **Bloom:** 프리팹의 `Subtle Bloom` 자식에 Global Volume과 은은한 Bloom 프로필이 들어 있습니다. 기본 Intensity는 `0.22`입니다. 카메라의 Volume Layer Mask에 프리팹의 레이어가 포함되어야 합니다. 기본 Default 레이어를 사용합니다.

Bloom은 카메라 화면 전체에 적용되는 효과이므로 씬의 다른 밝은 물체에도 영향을 줍니다. 프로젝트에서 이미 Bloom을 설정했다면 프리팹의 `Subtle Bloom` 자식을 끄고 기존 Volume을 사용할 수 있습니다. `CelestialFrameV3Look`의 **Enable Camera Post Processing**을 끄면 카메라 자동 설정도 비활성화됩니다.

프리팹에는 Tonemapping을 강제하는 설정이 없습니다. 데모 씬에는 보기 좋은 노출을 위한 ACES Tonemapping을 별도로 포함합니다. 프로젝트의 노출·Tonemapping·카메라 각도에 따라 색과 반사의 밝기는 달라질 수 있습니다.

## 조절할 값

ReMind의 Result용 색상 조정은 샴페인 골드·아이보리 반사와 따뜻한 백색 별빛을 사용합니다.
V3 재질과 셰이더를 공유하므로 Core, ReadyURP, AnimatedURP 및 데모에도 같은 색상이 적용됩니다.
기존 텍스처·형상·회전과 Bloom 설정은 유지하며, 중앙 S 이미지는 이번 조정에서 변경하지 않습니다.

| 항목 | 위치 | 기본값 / 설명 |
|---|---|---|
| 전체 회전 속도 | Core의 `CelestialFrameV3Idle > Speed Multiplier` | `1`; `0`은 정지 |
| 개별 고리 속도 | 같은 컴포넌트의 `Rings` | `1.5, -3, 3, -1.5, 1.5` 도/초 |
| 일시정지 중 회전 | `Use Unscaled Time` | 기본 켬; 게임 Time Scale과 별개로 회전 |
| 금색 | `Materials/CelestialV3_Gold.mat > Metal Color` | 샴페인 골드, RGB `(0.96, 0.85, 0.66)` |
| 반사 강도 | 같은 재질의 `Reflection Strength` | `1` |
| 금속 매끄러움 | 같은 재질의 `Smoothness` | `0.90`; 텍스처 A와 곱해짐 |
| 표면 결 | 같은 재질의 `Normal Strength` | `0.035` |
| 별빛 번짐 | `CelestialV3_Glow.mat > Tint`의 Alpha | `0.65` |
| 화면 Bloom | `Profiles/CelestialFrameV3_Bloom.asset` | Intensity `0.22`, Threshold `1.05` |

`CelestialFrameV3_AnimatedURP.prefab`은 스크립트 회전 대신 FBX의 240초 루프를 Animator로 재생하는 버전입니다. 두 프리팹 중 하나만 사용하세요. Animator 버전은 기본적으로 게임 Time Scale을 따릅니다.

## 구성과 사양

- 회전 고리 5개, 전체 메시 7개, 삼각형 총 30,000개
- 고리마다 `Tilt_* > Spin_* > Mesh` 구조: Tilt로 기울기를, Spin으로 회전을 분리
- 240초 주기의 Idle 애니메이션, 30fps, 끝과 시작의 포즈 일치
- 별·발광 메시 포함, 중앙 랭크 문자·UI·참고 이미지의 배경은 제외
- `CelestialFrameV3_Core.prefab`: 모델과 회전만 포함
- `CelestialFrameV3_ReadyURP.prefab`: 모델·회전·금속·별빛·Bloom·카메라 설정 포함
- `CelestialFrameV3_AnimatedURP.prefab`: 동일한 외형과 효과, Animator 애니메이션

패키지에 든 `Settings/CelestialFrameV3_URP.asset`과 Forward Renderer는 데모용입니다. 기존 프로젝트의 Graphics/Quality 설정을 교체할 필요가 없습니다. 이미 URP를 사용하는 프로젝트의 파이프라인을 그대로 사용할 수 있습니다.

## 제공 파일

- `Deliverables/v3/CelestialFrameV3_URP.unitypackage`: Unity에서 가져올 패키지
- `Deliverables/v3/CelestialFrameV3.fbx`: 정적 FBX
- `Deliverables/v3/CelestialFrameV3_Idle.fbx`: 애니메이션 FBX
- `Deliverables/v3/CelestialFrameV3.blend`: 수정용 Blender 원본
- `Deliverables/v3/Textures`: 금속 표면 및 별빛 텍스처
- `Preview/v3`: 디자인 미리보기와 실제 Unity 렌더
- `Source`: v3 모델 생성기, Unity 런타임 스크립트·셰이더 및 패키지 생성기

Unity **6000.3.15f1 / URP 17.3.0**에서 다섯 고리의 애니메이션, 240초 루프, 금속 셰이더, Post Processing 및 3D·2D Renderer의 실제 렌더를 검증했습니다. 검증 결과는 `Deliverables/v3/unity_validation.json`에 기록됩니다. 이 패키지는 URP용입니다.
