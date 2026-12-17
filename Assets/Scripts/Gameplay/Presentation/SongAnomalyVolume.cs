using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace REmind.Gameplay.Presentation
{
    /// <summary>
    /// The "anomaly" look: colour fringing, a warped screen, noise and
    /// washed-out colour, mixed from the post-processing Volume effects.
    /// It runs while its object is active, so a song script turns it on and
    /// off by activating the Presentation Prefab (or a child) it sits in.
    /// </summary>
    public sealed class SongAnomalyVolume : MonoBehaviour
    {
        // Every value below is a placeholder until the look is decided (2026-12-17).
        [SerializeField, Min(0f)] private float fadeInSeconds = 0.3f;
        [SerializeField, Range(0f, 1f)] private float chromaticAberration = 1f;
        [SerializeField, Range(-1f, 1f)] private float lensDistortion = -0.35f;
        [SerializeField, Range(0f, 1f)] private float filmGrain = 0.8f;
        [SerializeField, Range(-100f, 100f)] private float saturation = -40f;
        [Tooltip("How much the strength jumps about (0 is steady).")]
        [SerializeField, Range(0f, 1f)] private float flicker = 0.3f;
        [SerializeField, Min(1f)] private float flickersPerSecond = 20f;
        [SerializeField] private float volumePriority = 100f;

        private Volume volume;
        private VolumeProfile profile;
        private float strength;
        private float flickerValue = 1f;
        private float nextFlickerIn;

        private void OnEnable()
        {
            if (!volume)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                volume = gameObject.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = profile;
            }
            volume.priority = volumePriority;
            Set<ChromaticAberration>().intensity.Override(chromaticAberration);
            Set<LensDistortion>().intensity.Override(lensDistortion);
            FilmGrain grain = Set<FilmGrain>();
            grain.intensity.Override(filmGrain);
            grain.response.Override(0.2f);
            Set<ColorAdjustments>().saturation.Override(saturation);
            strength = 0f;
            volume.weight = 0f;
            volume.enabled = true;
        }

        private T Set<T>() where T : VolumeComponent =>
            profile.TryGet(out T existing) ? existing : profile.Add<T>(true);

        private void Update()
        {
            strength = fadeInSeconds > 0f
                ? Mathf.MoveTowards(strength, 1f, Time.deltaTime / fadeInSeconds) : 1f;
            nextFlickerIn -= Time.deltaTime;
            if (nextFlickerIn <= 0f)
            {
                nextFlickerIn = 1f / flickersPerSecond;
                flickerValue = 1f - flicker * Random.value;
            }
            volume.weight = strength * flickerValue;
        }

        private void OnDisable()
        {
            if (volume) volume.enabled = false;
        }

        private void OnDestroy()
        {
            if (profile) Destroy(profile);
        }
    }
}
