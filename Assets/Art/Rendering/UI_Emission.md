# UI Emission

공용 UI Image용 URP Canvas Shader Graph입니다.

1. 새 Material을 만들고 Shader에서 **ReMind → UI → UI_Emission**을 선택합니다.
2. 기존 Image의 **Material**에 지정합니다. Source Image는 Image 컴포넌트에서 선택합니다.
3. **Emission**으로 발광 강도를 조절합니다. 기본값은 **1**, **0은 발광만 끄고 원래 이미지를 유지**합니다.

출력 RGB는 원본 RGB × (1 + Emission)이며 원본 PNG 알파를 따릅니다.
색·투명도는 Image.color와 CanvasGroup으로 조절합니다.
RectMask2D와 일반 UI Mask를 지원하며, 재질에 텍스처를 고정할 필요가 없습니다.
회전·시간·노이즈·별도 번짐·카메라 기능은 없습니다.

주변으로 퍼지는 Bloom은 카메라 Post Processing/Volume에서 설정합니다.
Screen Space Overlay Canvas에는 일반 카메라 Bloom이 기본적으로 적용되지 않습니다.
Bloom이 필요하면 Screen Space Camera 또는 World Space Canvas를 사용합니다.

기존 재질·프리팹·씬에는 자동 연결하지 않습니다.
