using System;
using UnityEngine;

namespace REmind.Gameplay.Presentation
{
    /// <summary>
    /// Cuts the screen into triangular shards and says where each one is
    /// while the screen breaks. Free of scene objects so it can be tested.
    /// </summary>
    public static class ScreenShardLayout
    {
        /// <summary>
        /// Three corners per shard, in screen space from (0,0) to (1,1). The
        /// shards cover the screen exactly once. Jitter (0 to 0.5) moves the
        /// inner grid points so the pieces are uneven.
        /// </summary>
        public static Vector2[] Build(int columns, int rows, float jitter, int seed)
        {
            if (columns < 1) throw new ArgumentOutOfRangeException(nameof(columns));
            if (rows < 1) throw new ArgumentOutOfRangeException(nameof(rows));
            jitter = Mathf.Clamp(jitter, 0f, 0.5f);
            var random = new System.Random(seed);
            var points = new Vector2[(columns + 1) * (rows + 1)];
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= columns; x++)
                {
                    // Border points stay on the border so the screen stays covered.
                    float dx = x == 0 || x == columns ? 0f
                        : ((float)random.NextDouble() * 2f - 1f) * jitter;
                    float dy = y == 0 || y == rows ? 0f
                        : ((float)random.NextDouble() * 2f - 1f) * jitter;
                    points[y * (columns + 1) + x] =
                        new Vector2((x + dx) / columns, (y + dy) / rows);
                }
            var corners = new Vector2[columns * rows * 6];
            int next = 0;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    Vector2 a = points[y * (columns + 1) + x];
                    Vector2 b = points[y * (columns + 1) + x + 1];
                    Vector2 c = points[(y + 1) * (columns + 1) + x];
                    Vector2 d = points[(y + 1) * (columns + 1) + x + 1];
                    // The diagonal alternates so the cracks do not all lean one way.
                    if (random.Next(2) == 0)
                    {
                        corners[next++] = a; corners[next++] = c; corners[next++] = b;
                        corners[next++] = b; corners[next++] = c; corners[next++] = d;
                    }
                    else
                    {
                        corners[next++] = a; corners[next++] = c; corners[next++] = d;
                        corners[next++] = a; corners[next++] = d; corners[next++] = b;
                    }
                }
            return corners;
        }

        /// <summary>
        /// How far one shard has broken away (0 whole, 1 fully apart) when the
        /// whole break is at <paramref name="amount"/>. Shards near the impact
        /// go first; <paramref name="ripple"/> is how much later the far ones follow.
        /// </summary>
        public static float ShardProgress(float amount, float distance01, float ripple)
        {
            ripple = Mathf.Max(0f, ripple);
            float progress = Mathf.Clamp01(amount * (1f + ripple) - ripple * Mathf.Clamp01(distance01));
            // Fast at first, settling at the end.
            return 1f - (1f - progress) * (1f - progress);
        }
    }
}
