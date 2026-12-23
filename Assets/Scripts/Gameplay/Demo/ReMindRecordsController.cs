using System;
using System.Collections.Generic;
using System.Text;
using REmind.Charting;
using REmind.Common.UI;
using REmind.Gameplay.Characters;
using REmind.Gameplay.Records;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace REmind.Gameplay.Demo
{
    /// <summary>
    /// ReMind menu: overview, per-song records and collection. Read-only; it
    /// shows what <see cref="PlayRecordList"/> and AppRoot report.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ReMindRecordsController : MonoBehaviour
    {
        // Taken from SongContentLibrary in Start.
        private MusicCatalog catalog;
        [SerializeField] private NavigationScope scope;
        // Overview, Songs, Collection, in that order.
        [SerializeField] private Button[] tabButtons = new Button[0];
        [SerializeField] private GameObject[] tabPanels = new GameObject[0];
        [SerializeField] private TMP_Text overviewText;
        [SerializeField] private TMP_Text songTitle;
        [SerializeField] private TMP_Text songRows;
        [SerializeField] private TMP_Text songPage;
        [SerializeField] private Button previousSong;
        [SerializeField] private Button nextSong;
        [SerializeField] private TMP_Text collectionText;
        [SerializeField] private Button homeButton;

        private List<SongRecord> songs = new List<SongRecord>();
        private int songIndex;

        public int ActiveTab { get; private set; }

        private void Awake()
        {
            for (int index = 0; index < tabButtons.Length; index++)
            {
                int tab = index;
                tabButtons[index].onClick.AddListener(() => ShowTab(tab));
            }
            previousSong.onClick.AddListener(() => StepSong(-1));
            nextSong.onClick.AddListener(() => StepSong(1));
            homeButton.onClick.AddListener(ReturnHome);
            scope.SetCancelAction(ReturnHome);
        }

        private void Start()
        {
            AppRoot app = AppRoot.Current;
            catalog = SongContentLibrary.Catalog;
            Present(app && catalog ? LoadSongs(app) : null, app);
        }

        private static void ReturnHome() => AppRoot.NavigateToScene("Home");

        private List<SongRecord> LoadSongs(AppRoot app)
        {
            var sources = new List<(SongContent, IReadOnlyList<RecordChartSource>)>();
            foreach (MusicCatalogEntry entry in catalog.Songs)
            {
                if (entry == null || !entry.SongData) continue;
                SongContent song;
                try
                {
                    song = entry.SongData.ToContent();
                }
                catch (FormatException exception)
                {
                    // Music Select skips the same broken entry.
                    Debug.LogWarning("Records skipped " + entry.MusicId + ": " +
                        exception.Message, this);
                    continue;
                }
                var charts = new List<RecordChartSource>();
                foreach (MusicDifficultyEntry difficulty in entry.Difficulties)
                    charts.Add(new RecordChartSource(difficulty.DifficultyId,
                        difficulty.DisplayName, difficulty.LevelText));
                sources.Add((song, charts));
            }
            return PlayRecordList.Build(sources, app.GetSongAccess,
                app.TryGetChartProgress);
        }

        /// <summary>Fills all three tabs. Separate from Start so tests can feed rows.</summary>
        public void Present(List<SongRecord> records, AppRoot app)
        {
            songs = records ?? new List<SongRecord>();
            RecordOverview overview = PlayRecordList.Summarize(songs);
            long fragments = app ? app.MemoryFragmentCount : 0L;
            overviewText.text =
                "플레이 횟수  " + overview.TotalPlayCount.ToString("N0") + "\n" +
                "클리어한 채보  " + overview.ClearedCharts + " / " +
                overview.ChartCount + "\n" +
                "기억 조각  " + fragments.ToString("N0");

            var collection = new StringBuilder("보유 캐릭터\n");
            int owned = 0;
            for (int index = 0; app && app.TryGetCharacterEntryAt(index,
                     out CharacterDefinitionAsset entry); index++)
            {
                if (!app.IsCharacterOwned(entry.CharacterId)) continue;
                owned++;
                collection.Append("  ").Append(entry.DisplayName);
                if (string.Equals(entry.CharacterId, app.EquippedCharacterId,
                        StringComparison.Ordinal))
                    collection.Append("  (장착 중)");
                collection.Append('\n');
            }
            if (owned == 0) collection.Append("  없음\n");
            collection.Append("\n기억 조각  ").Append(fragments.ToString("N0"));
            collectionText.text = collection.ToString();

            songIndex = 0;
            RefreshSong();
            ShowTab(0);
        }

        public void ShowTab(int tab)
        {
            ActiveTab = Mathf.Clamp(tab, 0, tabPanels.Length - 1);
            for (int index = 0; index < tabPanels.Length; index++)
                tabPanels[index].SetActive(index == ActiveTab);
        }

        private void StepSong(int step)
        {
            if (songs.Count == 0) return;
            songIndex = (songIndex + step + songs.Count) % songs.Count;
            RefreshSong();
        }

        private void RefreshSong()
        {
            previousSong.interactable = nextSong.interactable = songs.Count > 1;
            if (songs.Count == 0)
            {
                songTitle.text = "표시할 곡이 없습니다.";
                songRows.text = string.Empty;
                songPage.text = string.Empty;
                return;
            }
            SongRecord song = songs[songIndex];
            songTitle.text = song.Title;
            songPage.text = (songIndex + 1) + " / " + songs.Count;
            var text = new StringBuilder();
            foreach (ChartRecordRow row in song.Charts)
            {
                text.Append(row.Chart.DisplayName).Append("  Lv.")
                    .Append(row.Chart.Level).Append("    ");
                if (!row.HasRecord)
                {
                    text.Append("기록 없음\n");
                    continue;
                }
                ChartProgressSnapshot progress = row.Progress;
                text.Append(Math.Floor(progress.BestScore).ToString("N0"))
                    .Append("  ").Append(progress.BestRank.ToLabel())
                    .Append("    콤보 ").Append(progress.MaxCombo)
                    .Append("    플레이 ").Append(progress.PlayCount).Append("회    ")
                    .Append(progress.Cleared ? "클리어" : "미클리어").Append('\n');
            }
            songRows.text = text.ToString();
        }
    }
}
