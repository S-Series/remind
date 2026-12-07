using REmind.Common;
using REmind.Gameplay.Input.Judgement;
using UnityEngine;

namespace REmind.Gameplay.Effects
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class HitSoundPlayer : MonoBehaviour
    {
        [SerializeField] private NoteJudgementSystem judgementSystem;
        [SerializeField] private AudioSource audioSource;
        [SerializeField, Min(0f)] private float trimStartMs;

        private AudioClip preparedClip;

        private void Awake()
        {
            if (!audioSource)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (!judgementSystem)
            {
                judgementSystem = FindFirstObjectByType<NoteJudgementSystem>();
            }

            if (!audioSource || !judgementSystem)
            {
                Debug.LogError(
                    "HitSoundPlayer requires an AudioSource and NoteJudgementSystem.",
                    this);
                enabled = false;
                return;
            }

            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;
            preparedClip = HitSoundClip.TrimLeadIn(audioSource.clip, trimStartMs, this);
        }

        private void OnEnable()
        {
            if (judgementSystem)
            {
                judgementSystem.NoteJudged += HandleNoteJudged;
            }
        }

        private void OnDisable()
        {
            if (judgementSystem)
            {
                judgementSystem.NoteJudged -= HandleNoteJudged;
            }
        }

        private void OnDestroy()
        {
            if (preparedClip)
            {
                Destroy(preparedClip);
            }
        }

        public bool Play()
        {
            AudioClip clip = preparedClip ? preparedClip : audioSource.clip;

            if (!clip)
            {
                return false;
            }

            LocalGameSettingsStore settings = AppRoot.Current
                ? AppRoot.Current.Settings : null;
            if (settings != null &&
                settings.HitSound == LocalGameSettingsStore.HitSoundStyle.None)
                return false;
            float styleVolume = 1f;
            audioSource.pitch = 1f;
            if (settings != null)
            {
                audioSource.spatialBlend = settings.SpatialAudio ? 0.35f : 0f;
                switch (settings.HitSound)
                {
                    case LocalGameSettingsStore.HitSoundStyle.Soft:
                        styleVolume = 0.65f;
                        audioSource.pitch = 0.9f;
                        break;
                    case LocalGameSettingsStore.HitSoundStyle.Sharp:
                        audioSource.pitch = 1.12f;
                        break;
                }
            }
            audioSource.PlayOneShot(clip,
                styleVolume * (settings != null ? settings.SfxVolume : 1f));
            return true;
        }

        private void HandleNoteJudged(NoteJudgementEvent judgementEvent)
        {
            if (judgementEvent.Result == JudgeResult.PerfectPlus ||
                judgementEvent.Result == JudgeResult.Perfect)
            {
                Play();
            }
        }
    }
}
