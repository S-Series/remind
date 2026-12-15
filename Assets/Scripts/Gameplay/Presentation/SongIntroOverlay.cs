using System;
using System.Globalization;
using REmind.Charting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace REmind.Gameplay.Presentation
{
    /// <summary>
    /// The one window shown over a covered scene change. It lives under AppRoot,
    /// so it stays up while scenes swap. Motion is two Animator states, "In" and
    /// "Out"; this component only starts them and reports when they finish.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SongIntroOverlay : MonoBehaviour
    {
        private const string InState = "In";
        private const string OutState = "Out";

        [SerializeField] private GameObject window;
        [SerializeField] private Animator animator;

        [Header("Song")]
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text artist;
        [SerializeField] private Image jacket;
        [SerializeField] private Image difficultyPlate;
        [SerializeField] private TMP_Text difficultyName;
        [SerializeField] private TMP_Text level;
        [SerializeField] private TMP_Text charter;
        [SerializeField] private TMP_Text bpm;
        // easy, normal, hard, chaos, extra
        [SerializeField] private Color[] difficultyColors = new Color[SongChartFiles.Count];

        [Header("Player")]
        [SerializeField] private TMP_Text bestScore;
        [SerializeField] private TMP_Text rank;
        [SerializeField] private TMP_Text clearLamp;
        [SerializeField] private RawImage portrait;
        [SerializeField] private TMP_Text characterName;
        [SerializeField] private TMP_Text gauge;
        [SerializeField] private TMP_Text noteSpeed;
        [SerializeField] private TMP_Text offset;

        private string playing;

        public void Show(SongIntroInfo info)
        {
            if (info == null) throw new ArgumentNullException(nameof(info));
            Set(title, info.Title);
            Set(artist, info.Artist);
            if (jacket) jacket.sprite = info.Jacket;
            if (difficultyPlate)
                for (int index = 0; index < SongChartFiles.Count &&
                     index < difficultyColors.Length; index++)
                    if (SongChartFiles.GetDifficultyId(index) == info.DifficultyId)
                        difficultyPlate.color = difficultyColors[index];
            Set(difficultyName, info.DifficultyName);
            Set(level, string.IsNullOrEmpty(info.Level) ? "-" : info.Level);
            Set(charter, info.Charter);
            Set(bpm, SongIntroInfo.FormatBpm(info.BpmMin, info.BpmMax));

            Set(bestScore, info.HasRecord
                ? Math.Round(info.BestScore).ToString("0", CultureInfo.InvariantCulture)
                : "0");
            Set(rank, info.HasRecord ? info.BestRank.ToLabel() : "-");
            Set(clearLamp, info.HasRecord && info.BestLamp != ClearLamp.None
                ? info.BestLamp.ToString().ToUpperInvariant() : "-");
            if (portrait)
            {
                portrait.texture = info.Portrait;
                portrait.uvRect = info.PortraitUv;
                portrait.enabled = info.Portrait;
            }
            Set(characterName, info.CharacterName);
            Set(gauge, info.HasGauge ? info.GaugeType.ToString().ToUpperInvariant() : "-");
            Set(noteSpeed, info.NoteSpeed.ToString("0.0#", CultureInfo.InvariantCulture));
            Set(offset, SongIntroInfo.FormatOffset(info.JudgementOffsetMs) + " / " +
                SongIntroInfo.FormatOffset(info.VisualOffsetMs));
        }

        public void PlayIn() => Play(InState);

        public void PlayOut() => Play(OutState);

        /// <summary>True once the In or Out started last has played to its end.</summary>
        public bool IsAnimationFinished
        {
            get
            {
                if (!animator || !animator.isActiveAndEnabled) return true;
                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
                return state.IsName(playing) && state.normalizedTime >= 1f;
            }
        }

        public void Hide()
        {
            if (window) window.SetActive(false);
        }

        private void Awake() => Hide();

        private void Play(string state)
        {
            playing = state;
            if (window) window.SetActive(true);
            if (!animator || !animator.isActiveAndEnabled) return;
            animator.Play(state, 0, 0f);
            // Apply the first frame now, so the old pose never shows for a frame.
            animator.Update(0f);
        }

        private static void Set(TMP_Text label, string value)
        {
            if (label) label.text = string.IsNullOrEmpty(value) ? "-" : value;
        }
    }
}
