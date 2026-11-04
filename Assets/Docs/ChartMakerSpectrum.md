# ChartMaker Guide and Spectrogram

## Display and use

ChartAudioSpectrogram draws the loaded audio on the existing
MakingCanvas/Scroll Field/Content/Spectrum Field. Frequency is horizontal,
from 0 Hz on the left to half the clip sample rate on the right. Sound strength
is color, from transparent silence through blue/teal to yellow. Audio time rises
vertically along the editing grid. Frequency Width controls the full image width
before the user-authored X scale; changes in the Inspector update cached tiles.
The restored component retains its GUID and former waveformWidth serialization.
The latest user field position, anchors, parent and scale are preserved. There
is one active display, without a mode toggle or low-frequency enhancement.

## Display Contrast

Display Contrast changes opacity only, retaining the original palette, FFT
values, frequency bins and time coordinates. With Onset Emphasis at 0, contrast 1 exactly restores the original
mapping; the default 2 suppresses weak tails using alpha raised to that power.
The Inspector range is 1 to 4. A truly sustained sound keeps its real duration.
Weak intended signals also become less visible. Contrast cannot improve FFT
time resolution or separate physically overlapping sound events.

Cached tiles retain their original intensity bytes, at most 32.25 KiB per tile including context
(387 KiB over twelve tiles), so changing contrast remaps textures without
restarting FFT or moving the mesh. GPU textures remain CPU-unreadable; remapping
replaces those textures from the bounded intensity cache.

## Onset Emphasis

Onset Emphasis is 0 to 1, default 1. At 0 the Display Contrast result is
unchanged. At 1, the following controls are fully applied:

- Onset Brightness: RGB multiplier 1 to 2, default 1.25, applied in proportion
  to positive per-column energy rise. Stable sustain keeps its original RGB.
- Sustain Opacity: alpha multiplier 0 to 1, default 0.1 for stable/decaying
  columns; full onsets retain the existing alpha. 0 hides stable sustain, 1
  retains it. Brightness 1 and opacity 0.25 restore the previous onset display.

Display Contrast is applied first, then these onset controls. RGB is raised
for attacks even when alpha is already 1, rather than increasing alpha into
clipping. This is an SDR texture: RGB channels clamp at 1, and actual screen
brightness depends on saturation, blending and color space, not an exact 25%
perceived increase. Silence remains transparent; raw FFT intensities and time/
frequency positions do not change. Changes of 3 intensity levels or less
(about 0.94 dB) are ignored; an increase of about 6 dB gets full emphasis.

Each tile includes one preceding FFT window at the same absolute hop grid,
even when requested out of order or rebuilt at another LOD. This context is
not rendered. There is no tile-start pulse, timed flashing or global onset
normalization. A new frequency can stand out over an existing sustained tone.
A same-frequency retrigger needs a measurable energy rise; a perfectly masked
attack, slow swell or transient skipped by coarse LOD may remain indistinct.
Hann-window temporal blur is unchanged. This is a visual aid, not beat detection.

## Timing and coordinates

    chartTimeMs = audioTimeMs + ChartCore.StartCorrectionMs
    chartY = TimingMap.PositionAtTime(chartTimeMs) / ChartHolder.PositionUnitsPerWorldUnit

ChartAudioTimeline and the existing timing-only ChartHolder adapter are retained.
They use the same correction sign and ChartCompiler BPM events as Test Play,
even with unfinished Long notes. Invalid timing hides the display. Each row and
every BPM boundary splits the UI mesh, including changes inside a tile. Explicit
GuideField-to-Spectrum conversion preserves Y alignment across different field
transforms, parent zoom and viewport scrolling. Line-speed effects do not affect
the editing grid and are not applied here. Graphics do not intercept raycasts.

## Analysis, bounds and lifecycle

The restored analysis uses 2048-sample Hann FFT windows, 256 linear-frequency
columns, and at most 128 time rows per tile. It averages channel powers, so
opposite-phase stereo does not cancel. Power from -80 to 0 dB maps to color;
AudioSource playback volume does not change source spectral power.

Normal row spacing is approximately 20ms. It doubles when low BPM or distant
zoom would require more than eight visible/neighbor tiles. Twelve textures are
cached by LRU, each at most 256x128 RGBA without mipmaps, about 1.5 MiB of texture
payload in total. The copied input for one tile is at most 1.008 MiB per channel including context;
this is bounded to a tile, not a full-song PCM scan or image. PCM reads are on
the main thread, at most eight windows and 32768 interleaved samples per frame
for supported Unity audio channel counts. A frame guard also applies across
cancellation/restart. One FFT worker reads copied arrays only, never Unity
objects. Main-thread code creates and destroys textures/UI.

At distant zoom, FFT spacing can exceed the window length and omit short
transients. This is the original spectrogram resolution limit; waveform peak
preservation is not a spectrogram guarantee. No new resampling algorithm or
performance framework was introduced for this restore.

Clip-end windows are zero-padded without wrapping the clip start into the tail.
Audio loading, replacement and failure clear old visuals. Correction/BPM or
transform changes reuse spectral cache and update geometry. Disable, obsolete
work and scene exit cancel reading/analysis and release owned textures and UI.
The existing onset/offset analyzer and its popup spectrum remain intact.

## Scroll boundary

ChartScroll wheel/zoom targets and ScrollRect drag/inertia use the same Content
rectangle bounds, including native pivot padding when Content is smaller than
the viewport. Child guide pools and spectrum tiles do not define the scroll
range. Clamped movement replaces Elastic with zero elasticity, so dragging
cannot rubber-band beyond the lower edge before snapping back. Smooth wheel
motion and interior inertia remain. Existing Content anchors, size, scale and
viewport margin are respected; there is no hardcoded chart-time-zero clamp or
change to audio correction. Negative chart/audio positions within the authored
margin remain visible. The display does not create extra infinite pre-roll.

## Guide colors

Measure Guide Color, Quarter Guide Color, Guide Color and Subdivision Guide
Alpha retain existing behavior. Existing 1/4, 1/2 and 3/4 measure lines use the
quarter color; measure starts retain priority. No additional grid is inserted.

## Verification

ChartSpectrogramTests covers known frequency, silence, reverse-phase stereo,
amplitude, cancellation, correction signs, timing/mesh BPM boundaries, invalid
and incomplete authoring data, and guide colors. Current restore evidence is
under Logs/ChartMakerSpectrogramReturn/20261019. Actual scene probes use a
separate isolated company/product identity, with raw original PlayerPrefs
snapshots compared before/after. Original Unity is not saved, switched, played
or closed by this task. Historical 10/16 results are not proof of this restore.


2026-10-19 restore: focused C# compile passed with zero errors/warnings. All
12 unit cases and the separate actual-scene DX11 probe passed, 13/13 total.
Render pixels verified 3kHz, silence and a short 6kHz pulse after a BPM boundary
inside a tile. Correction +/-125ms, tempo/zoom and mismatched field transforms,
cache reuse, ten-minute audio bounds, short/empty source, replacement, failure,
cancellation and recovery passed. Original ChartMaker preference raw values
were unchanged, and isolated company/product settings were restored byte-for-
byte. Temporary probes were removed. Native MCP confirmed the original project,
new component, unchanged RectTransform, clean ChartMaker scene and zero console
errors after compilation, with ready=true and is_stale=false. Original scene
save/load/play/close commands were not used.


2026-10-19 display contrast: focused C# compile passed with zero errors/warnings.
All 14 unit cases plus the isolated actual-scene DX11 comparison passed, 15/15.
For the same generated pulse, visible tail pixels (green > 0.08) decreased from
119 at contrast 1 to 115 at contrast 2; profile rows above alpha 0.15 decreased
from 25 to 23. Both profiles peaked at 1010 ms. Original FFT byte arrays,
generation, tile positions/scales and start times were retained. Replacement
textures were rebound and destroyed correctly, with no repeated replacement
while contrast stayed unchanged. Evidence: Logs/SpectrogramDisplayContrast/20261019.


2026-10-19 onset emphasis: focused C# compile had zero errors/warnings. All
23 unit cases plus the isolated ChartMaker DX11 scene comparison passed, 24/24.
Clip start/silence, independent frequency attacks, same-frequency energy rises,
20/40/80 ms absolute context grids, original FFT equality and 25% sustain alpha
passed. The real 2560 ms tile boundary matched the preceding tile's last FFT
row without a false onset. Changing emphasis reused cached FFT arrays, with
no analysis restart or geometry/time changes, and released/rebound textures.
Rendered green-value on/off ratios were 1.029 for onset, 0.567 for sustain,
0.988 for same-frequency retrigger and 0.964 for a new frequency. These pixel
ratios include rendering/interpolation and are not the alpha multiplier.
Evidence: Logs/SpectrogramOnsetEmphasis/20261019.


2026-10-19 independent controls and scroll edge: focused C# compile passed
with zero errors/warnings; 31 unit cases plus an actual isolated DX11 scene
probe passed, 32/32. At saved width 200 / scale 1 / contrast 4, start green
increased 0.458824 -> 0.592157 at brightness 1.25. Sustain stayed 0.239216
when only brightness changed, then decreased to 0.145098 at opacity 0.1.
Wheel and repeated boundary drag excursions/camera mismatches measured zero;
normal forward wheel, interior drag/inertia, pointer-anchored zoom and zoom at
the edge passed. The -125ms corrected audio start remained in the authored
lower margin. FFT cache identity, generation, mesh/time and authored scale
were retained during appearance edits. Evidence: Logs/SpectrumControlsScroll/20261019.
