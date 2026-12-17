using System;
using REmind.Charting;
using REmind.Gameplay.Demo;
using REmind.Gameplay.Input.Routing;
using REmind.Presentation;
using UnityEngine;

namespace REmind.Gameplay.Presentation
{
    /// <summary>
    /// Temporary look: a beam on a lane while its key is held, with or without
    /// a note. One beam per main column (ground and air keys share it) and one
    /// per ground side lane.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LaneHoldEffect : MonoBehaviour
    {
        private const int ColumnCount = 4;
        private const int BeamCount = ColumnCount + 2;

        [SerializeField] private DemoPlayController playController;
        [SerializeField] private RhythmInputRouter inputRouter;

        [Header("Look (temporary)")]
        [Tooltip("Pivot at the bottom. Empty uses a generated beam that fades out upward.")]
        [SerializeField] private Sprite beamSprite;
        [SerializeField] private Color color = new Color(1f, 1f, 1f, 0.35f);
        [Tooltip("Beam width as a share of the lane width.")]
        [SerializeField, Range(0f, 1f)] private float widthRatio = 0.9f;
        [Tooltip("How far the beam reaches up the lane from the judgement line, in lane units (a main lane is 10 wide).")]
        [SerializeField, Min(0f)] private float length = 40f;
        [Tooltip("Distance above the lane floor.")]
        [SerializeField] private float height = 0.05f;
        [SerializeField, Min(0f)] private float fadeInSeconds = 0.03f;
        [SerializeField, Min(0f)] private float fadeOutSeconds = 0.12f;
        [SerializeField] private int sortingOrder;

        private readonly SpriteRenderer[] beams = new SpriteRenderer[BeamCount];
        private readonly float[] levels = new float[BeamCount];
        private Transform holder;
        private Sprite generatedSprite;
        private Func<int, bool> isLanePressed;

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
            holder.SetPositionAndRotation(lineCenter, rotation);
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

                SpriteRenderer beam = beams[index];
                beam.enabled = levels[index] > 0f;
                if (!beam.enabled) continue;
                float laneWidth = NoteFieldLayout.HalfWidth * (index < ColumnCount ? 0.5f : 1f);
                beam.transform.localPosition = new Vector3(NoteFieldLayout.LaneX(lane), 0f, -height);
                beam.transform.localScale = new Vector3(
                    laneWidth * widthRatio / spriteSize.x, length / spriteSize.y, 1f);
                Color tint = color;
                tint.a *= levels[index];
                beam.color = tint;
                beam.sortingOrder = sortingOrder;
            }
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
