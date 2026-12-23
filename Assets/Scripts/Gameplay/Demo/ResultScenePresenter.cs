using System;
using System.Globalization;
using REmind.Charting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace REmind.Gameplay.Demo
{
    /// <summary>Displays a finished Game session without retaining its live systems.</summary>
    public sealed class ResultScenePresenter : MonoBehaviour
    {
        // Taken from SongContentLibrary in Start.
        private MusicCatalog catalog;
        [SerializeField] private TMP_Text songTitle;
        [SerializeField] private TMP_Text songArtist;
        [SerializeField] private TMP_Text jacketIllustrator;
        [SerializeField] private Image jacket;
        [SerializeField] private TMP_Text difficultyLevel;
        [SerializeField] private TMP_Text[] difficultyLabels = new TMP_Text[4];
        [SerializeField] private Image selectedDifficulty;
        [SerializeField] private TMP_Text scoreValue;
        [SerializeField] private TMP_Text rankValue;
        [SerializeField] private TMP_Text rankCaption;
        [SerializeField] private Image rankImage;
        [SerializeField] private ClearLampDisplay clearLamp = new ClearLampDisplay();
        [SerializeField] private Sprite[] rankSprites = new Sprite[5];
        // Frame drawn behind the rank letters; same RankGrade index as rankSprites.
        [SerializeField] private Image rankBorder;
        [SerializeField] private Sprite[] rankBorderSprites = new Sprite[0];
        // Shown only when this result opened story entries.
        [SerializeField] private Button newStoryButton;
        [SerializeField] private TMP_Text newStoryLabel;
        [SerializeField] private TMP_Text clearTypeValue;
        [SerializeField] private TMP_Text[] judgementCounts = new TMP_Text[4];
        [SerializeField] private TMP_Text[] judgementPercents = new TMP_Text[4];
        [SerializeField] private TMP_Text comboValue;
        [SerializeField] private TMP_Text accuracyValue;
        [SerializeField] private Image accuracyFill;
        [SerializeField] private Button retryButton;
        [Header("Player Progress")]
        [SerializeField] private GameObject newRecordLabel;
        [SerializeField] private GameObject newRecordUnderline;
        [SerializeField] private GameObject memorySection;
        [SerializeField] private TMP_Text memoryTitle;
        [SerializeField] private TMP_Text memorySubtitle;
        [SerializeField] private TMP_Text memoryQuote;
        [SerializeField] private GameObject rewardSection;
        [SerializeField] private TMP_Text rewardLabel;
        [SerializeField] private TMP_Text fragmentCount;
        [SerializeField] private TMP_Text fragmentName;
        [SerializeField] private GameObject otherReward;
        [Header("Content awaiting its own data source")]
        [SerializeField] private GameObject rightQuoteSection;
        [SerializeField] private GameObject songMemo;
        [SerializeField] private GameObject songQuote;

        private float fullAccuracyWidth;

        private void Awake()
        {
            if (accuracyFill) fullAccuracyWidth = accuracyFill.rectTransform.sizeDelta.x;
        }

        private void Start()
        {
            HideUnbackedContent();
            catalog = SongContentLibrary.Catalog;
            if (AppRoot.Current && AppRoot.Current.TryTakeResult(out GameResultSnapshot result))
                Present(result);
            else
                PresentMissingResult();
        }

        public void Present(GameResultSnapshot result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            HideUnbackedContent();
            bool newRecord = AppRoot.Current &&
                AppRoot.Current.LastResultIsNewRecord;
            if (newRecordLabel)
            {
                bool hasVisual = !newRecordLabel.TryGetComponent(out Image image) || image.sprite;
                newRecordLabel.SetActive(newRecord && hasVisual);
            }
            if (newRecordUnderline) newRecordUnderline.SetActive(newRecord);
            MusicCatalogEntry entry = catalog ? catalog.FindSong(result.MusicId) : null;
            SongContent song = null;
            if (entry?.SongData)
            {
                try
                {
                    song = entry.SongData.ToContent();
                    if (song.MusicId != result.MusicId) song = null;
                }
                catch (FormatException exception)
                {
                    Debug.LogError("Result song data is invalid: " + exception.Message, this);
                }
            }

            Set(songTitle, song?.Title ?? result.MusicId);
            Set(songArtist, song?.Artist ?? string.Empty);
            Set(jacketIllustrator, song?.JacketIllustrator ?? string.Empty);
            if (jacket)
            {
                jacket.sprite = entry?.GetJacket(result.DifficultyId);
                jacket.enabled = jacket.sprite;
            }
            UpdateDifficulty(entry, result.DifficultyId);
            MusicDifficultyEntry difficulty = entry?.FindDifficulty(result.DifficultyId);
            Set(difficultyLevel, !string.IsNullOrEmpty(difficulty?.LevelText)
                ? difficulty.LevelText : "—");
            Set(scoreValue, Math.Round(result.DisplayScore).ToString("N0", CultureInfo.InvariantCulture));
            Set(rankValue, result.Rank.ToLabel());
            if (rankImage)
            {
                rankImage.sprite = (uint)result.Rank < rankSprites.Length
                    ? rankSprites[(int)result.Rank] : null;
                rankImage.enabled = rankImage.sprite;
            }
            if (rankBorder)
            {
                rankBorder.sprite = (uint)result.Rank < rankBorderSprites.Length
                    ? rankBorderSprites[(int)result.Rank] : null;
                rankBorder.enabled = rankBorder.sprite;
            }
            clearLamp.Show(result.Lamp);
            string caption = result.IsAutoPlay ? "AUTO PLAY" :
                result.Lamp == ClearLamp.PM ? "PURE MEMORIZED" :
                result.Lamp == ClearLamp.AM ? "ALL MEMORIZED" :
                result.IsFailed ? "FAILED" : result.IsCleared ? "CLEAR" : "FINISHED";
            Set(rankCaption, caption);
            Set(clearTypeValue, caption);

            int[] counts = { result.PerfectPlus, result.Perfect,
                result.Great, result.Miss };
            for (int index = 0; index < counts.Length; index++)
            {
                SetAt(judgementCounts, index, counts[index].ToString("N0", CultureInfo.InvariantCulture));
                double percent = result.TotalNoteCount > 0
                    ? counts[index] * 100d / result.TotalNoteCount : 0d;
                SetAt(judgementPercents, index,
                    percent.ToString("0.0", CultureInfo.InvariantCulture) + "%");
            }
            Set(comboValue, result.MaxCombo.ToString("N0", CultureInfo.InvariantCulture) +
                " / " + result.TotalNoteCount.ToString("N0", CultureInfo.InvariantCulture));
            Set(accuracyValue, (result.ScoreRatio * 100d).ToString("0.0",
                CultureInfo.InvariantCulture) + "%");
            if (accuracyFill)
            {
                Vector2 size = accuracyFill.rectTransform.sizeDelta;
                size.x = fullAccuracyWidth * (float)result.ScoreRatio;
                accuracyFill.rectTransform.sizeDelta = size;
            }
            PresentProgress(result);
            PresentReward(result);
            int newStories = AppRoot.Current && !result.IsAutoPlay
                ? AppRoot.Current.LastResultNewStoryIds.Count : 0;
            if (newStoryButton) newStoryButton.gameObject.SetActive(newStories > 0);
            Set(newStoryLabel, "새 이야기 " + newStories + "편 · 읽기");
            if (retryButton) retryButton.interactable = true;
        }

        private void PresentReward(GameResultSnapshot result)
        {
            if (!rewardSection || !AppRoot.Current || result.IsAutoPlay ||
                AppRoot.Current.LastResultMemoryFragments <= 0) return;
            Set(rewardLabel, "기억 조각 · 보유 " +
                AppRoot.Current.MemoryFragmentCount);
            Set(fragmentCount, "× " + AppRoot.Current.LastResultMemoryFragments);
            Set(fragmentName, "기억 조각");
            Hide(otherReward);
            rewardSection.SetActive(true);
        }

        private void PresentProgress(GameResultSnapshot result)
        {
            if (!memorySection || !AppRoot.Current ||
                !AppRoot.Current.TryGetChartProgress(result.MusicId,
                    result.DifficultyId, out ChartProgressSnapshot progress))
                return;
            Set(memoryTitle, "플레이 기록");
            Set(memorySubtitle, "누적 " + progress.PlayCount +
                "회 · 최고 콤보 " + progress.MaxCombo);
            Set(memoryQuote, result.IsAutoPlay
                ? "AUTO PLAY는 기록에 반영되지 않습니다."
                : AppRoot.Current.LastResultWasFirstClear
                    ? "첫 클리어 기록!"
                    : progress.Cleared ? "클리어 기록 보유" : "클리어 기록 없음");
            memorySection.SetActive(true);
        }

        private void UpdateDifficulty(MusicCatalogEntry entry, string selectedId)
        {
            if (selectedDifficulty) selectedDifficulty.gameObject.SetActive(false);
            for (int index = 0; index < difficultyLabels.Length &&
                 index < MusicDifficultySlots.Count; index++)
            {
                TMP_Text label = difficultyLabels[index];
                if (!label) continue;
                string id = MusicDifficultySlots.GetId(entry?.Difficulties, index);
                if (index == difficultyLabels.Length - 1 &&
                    difficultyLabels.Length < MusicDifficultySlots.Count &&
                    selectedId == MusicDifficultySlots.GetId(entry?.Difficulties, 4))
                    id = selectedId;
                MusicDifficultyEntry difficulty = id == null ? null : entry?.FindDifficulty(id);
                bool selected = id != null && id == selectedId;
                label.gameObject.SetActive(selected);
                if (!selected) continue;
                string level = !string.IsNullOrEmpty(difficulty?.LevelText)
                    ? difficulty.LevelText : "—";
                label.text = (difficulty?.DisplayName ?? id.ToUpperInvariant()) + "   " + level;
                label.color = new Color(.91f, .93f, 1f);
                if (selectedDifficulty)
                {
                    RectTransform marker = selectedDifficulty.rectTransform;
                    Vector2 position = label.rectTransform.anchoredPosition;
                    position.x -= 14f;
                    marker.anchoredPosition = position;
                    selectedDifficulty.gameObject.SetActive(true);
                }
            }
        }

        private void PresentMissingResult()
        {
            Set(songTitle, "결과 데이터가 없습니다");
            Set(songArtist, string.Empty);
            Set(jacketIllustrator, string.Empty);
            if (jacket) jacket.enabled = false;
            UpdateDifficulty(null, string.Empty);
            Set(difficultyLevel, "—");
            Set(scoreValue, "—");
            Set(rankValue, "—");
            if (rankImage)
            {
                rankImage.sprite = null;
                rankImage.enabled = false;
            }
            if (rankBorder)
            {
                rankBorder.sprite = null;
                rankBorder.enabled = false;
            }
            clearLamp.Show(ClearLamp.None);
            Set(rankCaption, string.Empty);
            Set(clearTypeValue, "—");
            for (int index = 0; index < 4; index++)
            {
                SetAt(judgementCounts, index, "—");
                SetAt(judgementPercents, index, "—");
            }
            Set(comboValue, "—");
            Set(accuracyValue, "—");
            if (accuracyFill)
            {
                Vector2 size = accuracyFill.rectTransform.sizeDelta;
                size.x = 0f;
                accuracyFill.rectTransform.sizeDelta = size;
            }
            if (retryButton) retryButton.interactable =
                AppRoot.Current && AppRoot.Current.TryGetSelectedSong(out _);
        }

        private void HideUnbackedContent()
        {
            Hide(newRecordLabel);
            Hide(newRecordUnderline);
            Hide(rewardSection);
            Hide(memorySection);
            Hide(rightQuoteSection);
            Hide(songMemo);
            Hide(songQuote);
        }

        private static void Hide(GameObject value)
        {
            if (value) value.SetActive(false);
        }

        private static void Set(TMP_Text label, string value)
        {
            if (label) label.text = value;
        }

        private static void SetAt(TMP_Text[] labels, int index, string value)
        {
            if (labels != null && index < labels.Length) Set(labels[index], value);
        }
    }
}
