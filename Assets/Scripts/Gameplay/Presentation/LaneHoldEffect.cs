using System;
using REmind.Charting;
using REmind.Gameplay.Demo;
using REmind.Gameplay.Input.Judgement;
using REmind.Gameplay.Input.Routing;
using REmind.Presentation;
using UnityEngine;

namespace REmind.Gameplay.Presentation
{
    /// <summary>
    /// Temporary look: a beam standing on the judgement line of a lane while
    /// its key is held, with or without a note. It stands upright so a bending
    /// lane cannot drift away from it. One beam per main column (ground and air keys share it) and one
    /// per ground side lane.
    /// A judgement on the lane throws up a taller burst in the result's color
    /// that fades out, held key or not.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LaneHoldEffect : MonoBehaviour
    {
        private const int ColumnCount = 4;
        private const int BeamCount = ColumnCount + 2;

        [SerializeField] private DemoPlayController playController;
        [SerializeField] private RhythmInputRouter inputRouter;
        [SerializeField] private NoteJudgementSystem judgementSystem;

        [Header("Look (temporary)")]
        [Tooltip("Pivot at the bottom. Empty uses a generated beam that fades out upward.")]
        [SerializeField] private Sprite beamSprite;
        [SerializeField] private Color color = new Color(1f, 1f, 1f, 0.35f);
        [Tooltip("Beam width as a share of the lane width.")]
        [SerializeField, Range(0f, 1f)] private float widthRatio = 0.9f;
        [Tooltip("How tall the beam stands above the judgement line, in lane units (a main lane is 10 wide).")]
        [SerializeField, Min(0f)] private float length = 20f;
        [SerializeField, Min(0f)] private float fadeInSeconds = 0.03f;
        [SerializeField, Min(0f)] private float fadeOutSeconds = 0.12f;
        [Tooltip("Order in the Default sorting layer. The lane canvas is 2; notes are in the Notes layer above it.")]
        [SerializeField] private int sortingOrder = 3;

        [Header("Judgement burst (temporary)")]
        [SerializeField] private Color perfectPlusColor = new Color(0.45f, 0.85f, 1f, 0.9f);
        [SerializeField] private Color perfectColor = new Color(1f, 0.9f, 0.3f, 0.9f);
        [SerializeField] private Color greatColor = new Color(0.4f, 1f, 0.5f, 0.9f);
        [SerializeField] private Color missColor = new Color(1f, 0.3f, 0.3f, 0.9f);
        [Tooltip("Height the burst starts at, in lane units.")]
        [SerializeField, Min(0f)] private float burstStartLength = 20f;
        [Tooltip("Height the burst rises to as it fades out.")]
        [SerializeField, Min(0f)] private float burstLength = 45f;
        [SerializeField, Min(0.01f)] private float burstSeconds = 0.25f;

        private readonly SpriteRenderer[] bursts = new SpriteRenderer[BeamCount];
        private readonly float[] burstAges = new float[BeamCount];
        private readonly Color[] burstColors = new Color[BeamCount];
        private readonly bool[] burstActive = new bool[BeamCount];
        private readonly SpriteRenderer[] beams = new SpriteRenderer[BeamCount];
        private readonly float[] levels = new float[BeamCount];
        private Transform holder;
        private Sprite generatedSprite;
        private Func<int, bool> isLanePressed;

        private void OnEnable()
        {
            if (judgementSystem) judgementSystem.NoteJudged += HandleNoteJudged;
        }

        private void OnDisable()
        {
            if (judgementSystem) judgementSystem.NoteJudged -= HandleNoteJudged;
        }

        // Long note ticks and notes that went by unpressed stay quiet, and
        // Auto Play shows nothing, like the hold beams.
        private void HandleNoteJudged(NoteJudgementEvent judgement)
        {
            if (!judgement.IsTick && !judgement.IsAutomaticMiss &&
                !judgementSystem.IsAutoPlayEnabled)
                ShowJudgement(judgement.Lane, judgement.Result);
        }

        /// <summary>Starts the burst of a lane in the result's color. The center lane has none.</summary>
        public void ShowJudgement(int lane, JudgeResult result)
        {
            int index = lane >= 0 && lane < ColumnCount * 2 ? lane % ColumnCount
                : lane == (int)ChartLane.GroundLeft ? ColumnCount
                : lane == (int)ChartLane.GroundRight ? ColumnCount + 1 : -1;
            if (index < 0) return;
            switch (result)
            {
                case JudgeResult.PerfectPlus: burstColors[index] = perfectPlusColor; break;
                case JudgeResult.Perfect: burstColors[index] = perfectColor; break;
                case JudgeResult.Great: burstColors[index] = greatColor; break;
                case JudgeResult.Miss: burstColors[index] = missColor; break;
                default: return;
            }
            burstAges[index] = 0f;
            burstActive[index] = true;
        }

        private void LateUpdate()
        {
            if (!playController || !inputRouter || !playController.NoteField) return;
            Transform field = playController.NoteField;
            float scale = field.lossyScale.x;
            Tick(isLanePressed ??= inputRouter.IsLanePressed,
                playController.JudgementLinePosition +
                    field.right * (playController.JudgementLineOffset * scale),
                field.rotation, scale, Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (!generatedSprite) return;
            Texture2D texture = generatedSprite.texture;
            if (Application.isPlaying)
            {
                Destroy(generatedSprite);
                Destroy(texture);
            }
            else
            {
                DestroyImmediate(generatedSprite);
                DestroyImmediate(texture);
            }
        }

        /// <summary>
        /// Moves the beams to the judgement line and fades each one toward
        /// whether its lane is held. <paramref name="rotation"/> and
        /// <paramref name="scale"/> are the note field's.
        /// </summary>
        public void Tick(Func<int, bool> isPressed, Vector3 lineCenter,
            Quaternion rotation, float scale, float deltaTime)
        {
            EnsureBeams();
            // The field's -z is up from the lane floor; stand the sprites along it.
            holder.SetPositionAndRotation(lineCenter, rotation * Quaternion.Euler(-90f, 0f, 0f));
            holder.localScale = Vector3.one * scale;
            Vector2 spriteSize = beams[0].sprite.bounds.size;
            for (int index = 0; index < BeamCount; index++)
            {
                int lane = index < ColumnCount ? index
                    : (int)ChartLane.GroundLeft + index - ColumnCount;
                bool pressed = isPressed(lane) ||
                    (index < ColumnCount && isPressed(lane + ColumnCount));
                float seconds = pressed ? fadeInSeconds : fadeOutSeconds;
                levels[index] = seconds <= 0f ? (pressed ? 1f : 0f)
                    : Mathf.MoveTowards(levels[index], pressed ? 1f : 0f, deltaTime / seconds);

                float laneWidth = NoteFieldLayout.HalfWidth * (index < ColumnCount ? 0.5f : 1f);
                var position = new Vector3(NoteFieldLayout.LaneX(lane), 0f, 0f);
                UpdateBurst(index, position, laneWidth * widthRatio / spriteSize.x, spriteSize.y, deltaTime);

                SpriteRenderer beam = beams[index];
                beam.enabled = levels[index] > 0f;
                if (!beam.enabled) continue;
                beam.transform.localPosition = position;
                beam.transform.localScale = new Vector3(
                    laneWidth * widthRatio / spriteSize.x, length / spriteSize.y, 1f);
                Color tint = color;
                tint.a *= levels[index];
                beam.color = tint;
                beam.sortingOrder = sortingOrder;
            }
        }

        // Starts strong and eases out: the burst jumps up fast, slows, and its light dies away.
        private void UpdateBurst(int index, Vector3 position, float widthScale, float spriteHeight, float deltaTime)
        {
            SpriteRenderer burst = bursts[index];
            if (burstActive[index] && burstAges[index] >= burstSeconds) burstActive[index] = false;
            burst.enabled = burstActive[index];
            if (!burst.enabled) return;
            float remaining = 1f - burstAges[index] / burstSeconds;
            float fade = remaining * remaining;
            burst.transform.localPosition = position;
            burst.transform.localScale = new Vector3(widthScale,
                Mathf.Lerp(burstLength, burstStartLength, fade) / spriteHeight, 1f);
            Color tint = burstColors[index];
            tint.a *= fade;
            burst.color = tint;
            burst.sortingOrder = sortingOrder + 1;
            burstAges[index] += deltaTime;
        }

        private void EnsureBeams()
        {
            if (holder) return;
            holder = new GameObject("Lane Hold Beams").transform;
            holder.SetParent(transform, false);
            Sprite sprite = beamSprite ? beamSprite : generatedSprite = CreateBeamSprite();
            for (int index = 0; index < BeamCount; index++)
            {
                var beam = new GameObject($"Beam {index + 1}").AddComponent<SpriteRenderer>();
                beam.transform.SetParent(holder, false);
                beam.sprite = sprite;
                beam.enabled = false;
                beams[index] = beam;
            }
            for (int index = 0; index < BeamCount; index++)
            {
                var burst = new GameObject($"Burst {index + 1}").AddComponent<SpriteRenderer>();
                burst.transform.SetParent(holder, false);
                burst.sprite = sprite;
                burst.enabled = false;
                bursts[index] = burst;
            }
        }

        // A 1 x 1 unit white square that fades out toward the top.
        private static Sprite CreateBeamSprite()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float fade = 1f - y / (float)(size - 1);
                byte alpha = (byte)Mathf.RoundToInt(fade * fade * 255f);
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0f), size);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
