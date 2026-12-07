using System;
using UnityEngine;

namespace REmind.Common
{
    public static class HitSoundClip
    {
        public static AudioClip TrimLeadIn(AudioClip sourceClip, float trimStartMs, UnityEngine.Object context)
        {
            if (!sourceClip || trimStartMs <= 0f)
            {
                return null;
            }

            if (sourceClip.loadState == AudioDataLoadState.Unloaded &&
                !sourceClip.LoadAudioData())
            {
                Debug.LogWarning(
                    $"Could not preload hit sound: {sourceClip.name}",
                    context);
                return null;
            }

            int trimFrames = Mathf.Clamp(
                Mathf.RoundToInt(trimStartMs / 1000f * sourceClip.frequency),
                0,
                sourceClip.samples - 1);

            if (trimFrames == 0)
            {
                return null;
            }

            int channelCount = sourceClip.channels;
            float[] sourceData = new float[sourceClip.samples * channelCount];

            if (!sourceClip.GetData(sourceData, 0))
            {
                Debug.LogWarning(
                    $"Could not read hit sound data: {sourceClip.name}",
                    context);
                return null;
            }

            int remainingFrames = sourceClip.samples - trimFrames;
            float[] trimmedData = new float[remainingFrames * channelCount];
            Array.Copy(
                sourceData,
                trimFrames * channelCount,
                trimmedData,
                0,
                trimmedData.Length);

            AudioClip clip = AudioClip.Create(
                $"{sourceClip.name}_RuntimeTrimmed",
                remainingFrames,
                channelCount,
                sourceClip.frequency,
                false);

            if (!clip.SetData(trimmedData, 0))
            {
                UnityEngine.Object.Destroy(clip);
                Debug.LogWarning(
                    $"Could not prepare hit sound: {sourceClip.name}",
                    context);
                return null;
            }

            return clip;
        }
    }
}
