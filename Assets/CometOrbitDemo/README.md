# Comet orbit demo

`Assets/Tests/Test.unity` contains the reusable `CometOrbitDemo.prefab`, three tilted elliptical comet paths, nine small sparkles and a faint central glow. This is a presentation demo, independent of Game rules, ChartMaker and CelestialFrame materials. No image assets are generated or required.

## Use

Open Test and enter Play Mode. The existing Main Camera is reused at `(0, 1, -10)` with orthographic size `3.8`, HDR and URP post-processing. The original VideoPlayer GameObject is preserved but inactive, preventing its camera background and automatic audio from masking the demo. The original light remains unchanged.

The effect prefab has one root and creates its owned renderer children on enable during Play Mode. Instantiate it in another scene to reuse the effect. Its materials do not configure cameras or post-processing. Test's separate `CometOrbitDemo Bloom` Volume references `TestBloom.asset`: intensity `0.45`, threshold `1.1`, scatter `0.65`, clamp `8`. Bloom affects the Test camera's whole image; no global pipeline or other scene settings were changed.

## Inspector tuning

On `CometOrbitDemo`, edit `Orbits` for radii, XYZ tilt, start phase, degrees per second and HDR color. Positive and negative speeds produce opposite motion directions. Defaults:

| Orbit | Radii | Tilt XYZ | Phase / speed |
| --- | --- | --- | --- |
| Gold | 3 / 1.8 | 18 / -12 / 24 | 20° / 32° per second |
| Cyan | 2.65 / 1.65 | -22 / 18 / -32 | 145° / -43° per second |
| Violet | 2.35 / 2 | 30 / 24 / 68 | 265° / 25° per second |

- `Trail Duration`: default `1.6` seconds. Unity's TrailRenderer owns point aging.
- `Trail Width`: default `0.13` world units at unit root scale; scales by the largest absolute world scale axis.
- `Orbit Width`: default `0.012`; uses the same scale factor.
- `Head Size`: default `0.34` local units. Star quads face the rendering camera, including under rotated parents.
- `Speed Multiplier`: default `1`; `0` freezes orbital progression. `Use Unscaled Time` selects the position clock. Keep normal Time Scale for the demonstrated TrailRenderer aging behavior.
- Trail material `Flow Noise`: default `0.12`, range `0–0.3`. `Length Fade` is `1` on trails and `0` on the fixed orbit material.
- Star material `Star Rays` and `Glow Sharpness` control the procedural head. Center material disables rays and uses sharpness `3`.

Edit radii, tilt, orbit count, colors, material references and head size before entering Play, or restart Play after changing them. Fixed lines and material property blocks are initialized once; editing only an orbit during Play would move its head without rebuilding its line. Widths and trail duration update during Play. Runtime disable/re-enable resets time and clears history, retaining the existing owned children without duplicates.

## Rendering and movement

TrailRenderer Stretch UV has the newest head at U≈0 and oldest tail at U≈1 in the verified Unity version. The shader attenuates emitted RGB by vertex alpha, material alpha, width falloff, length falloff and flowing noise. `Blend One One` does not apply returned alpha automatically; the attenuation is performed explicitly. Both shaders preserve the destination alpha and test depth without writing depth or casting shadows.

Heads use HDR RGB with alpha clamped to `1`, avoiding accidental extra intensity from multiplying alpha along with tint. Trails taper through both the renderer width curve and its alpha gradient. The fixed loops do not receive the length fade. No shared materials are mutated at runtime; per-renderer tint uses property blocks.

Continuous parent movement and small rotation retain world-space trail history. Large one-frame jumps clear it after placing the head, preventing streaks: position delta > `max(0.1, largest absolute scale)` units, rotation > `45°`, or scale-vector delta > `max(0.1, largest absolute scale × 0.25)`. Re-enable places heads before clearing trails. The world-space history follows where the comet actually was, rather than rigidly moving old points with the parent.

## Verification

Unity `6000.3.15f1`, URP `17.3.0`, isolated Play Mode and Direct3D11 GPU captures verify three heads/trails and three fixed loops, time-separated movement, newest-head UV direction, alpha range `0–1`, Bloom contribution, disable/re-enable cleanup, continuous parent motion, teleport cleanup and independently moved/rotated/scaled prefab instantiation. Shader support/error checks passed. Evidence and limits: `Logs/IntegrationBaseline/20261014-comet-orbit/README.md`.

`Editor/CometOrbitDemoBuilder.cs` is the one-time asset setup command used in isolation. It rejects source-project execution and is not an in-app workflow. The source Test scene was patched narrowly against its latest hash rather than copied back from Unity's reserialized scene.
