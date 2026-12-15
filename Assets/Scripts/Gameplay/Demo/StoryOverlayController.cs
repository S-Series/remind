using System;
using System.Collections.Generic;
using REmind.Common.UI;
using REmind.Gameplay.Story;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace REmind.Gameplay.Demo
{
    /// <summary>
    /// Story list and reader, opened over Home or Result. It only shows the
    /// rows it is given; what is open or hidden is decided by StoryList.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StoryOverlayController : MonoBehaviour
    {
        [Header("List")]
        [SerializeField] private NavigationScope listScope;
        [SerializeField] private RectTransform rowContainer;
        [SerializeField] private Button rowTemplate;
        [SerializeField] private float rowSpacing = 64f;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text detailTitle;
        [SerializeField] private TMP_Text detailCharacters;
        [SerializeField] private TMP_Text detailBody;
        [SerializeField] private GameObject emptyLabel;
        [Header("Reader")]
        [SerializeField] private GameObject readerPanel;
        [SerializeField] private NavigationScope readerScope;
        [SerializeField] private TMP_Text readerTitle;
        [SerializeField] private TMP_Text readerBody;
        [SerializeField] private TMP_Text readerPage;
        [SerializeField] private TMP_Text readerError;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextLabel;

        private readonly List<Button> rowButtons = new List<Button>();
        private List<StoryRow> rows = new List<StoryRow>();
        private MenuNavigationController navigation;
        private Func<List<StoryRow>> rowSource;
        private Func<string, string> markRead;
        private Action closed;
        private int shownRow = -1;
        private int readerRow = -1;
        private int page;
        private bool readerOnly;
        private bool wired;

        public bool IsOpen => navigation;
        public bool IsReading => IsOpen && readerRow >= 0;
        public NavigationScope ListScope => listScope;
        public NavigationScope ReaderScope => readerScope;

        /// <param name="source">Called again after an entry is read, so states stay current.</param>
        /// <param name="saveRead">Returns null when saved, or the message to show.</param>
        /// <param name="openSingleEntry">One readable row opens straight into its text and closing it closes the overlay.</param>
        public bool Open(MenuNavigationController host, Func<List<StoryRow>> source,
            Func<string, string> saveRead, bool openSingleEntry, Action onClosed)
        {
            if (IsOpen || !host || source == null || saveRead == null) return false;
            // The overlay starts inactive, so Awake cannot do this.
            if (!wired)
            {
                wired = true;
                closeButton.onClick.AddListener(Close);
                previousButton.onClick.AddListener(PreviousPage);
                nextButton.onClick.AddListener(NextPage);
                listScope.SetCancelAction(Close);
                readerScope.SetCancelAction(() => CloseReader(false));
            }
            navigation = host;
            rowSource = source;
            markRead = saveRead;
            closed = onClosed;
            readerOnly = false;
            readerRow = -1;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            readerPanel.SetActive(false);
            RebuildRows();
            listScope.BindController(host);
            host.Push(listScope);
            if (openSingleEntry && rows.Count == 1 && rows[0].CanRead)
            {
                readerOnly = true;
                OpenReader(0);
            }
            return true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            MenuNavigationController host = navigation;
            if (host.ActiveScope == readerScope) host.Pop();
            navigation = null;
            readerRow = -1;
            readerPanel.SetActive(false);
            gameObject.SetActive(false);
            if (host.ActiveScope == listScope) host.Pop();
            Action callback = closed;
            closed = null;
            callback?.Invoke();
        }

        private void OnEnable() =>
            SceneManager.activeSceneChanged += OnActiveSceneChanged;

        private void OnDisable() =>
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;

        // The host navigation belongs to the old scene and is already gone.
        private void OnActiveSceneChanged(Scene previous, Scene next)
        {
            navigation = null;
            closed = null;
            readerRow = -1;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen || navigation.ActiveScope != listScope) return;
            EventSystem events = EventSystem.current;
            GameObject selected = events ? events.currentSelectedGameObject : null;
            int index = selected
                ? rowButtons.FindIndex(button => button.gameObject == selected) : -1;
            if (index != shownRow) ShowDetail(index);
        }

        private void RebuildRows()
        {
            foreach (Button button in rowButtons)
            {
                if (!button) continue;
                // EditMode tests drive this overlay too.
                if (Application.isPlaying) Destroy(button.gameObject);
                else DestroyImmediate(button.gameObject);
            }
            rowButtons.Clear();
            rows = rowSource() ?? new List<StoryRow>();
            var nodes = new List<NavigationNode>();
            NavigationNode initial = null;
            for (int index = 0; index < rows.Count; index++)
            {
                int captured = index;
                Button button = Instantiate(rowTemplate, rowContainer);
                button.name = "Story Row " + index;
                ((RectTransform)button.transform).anchoredPosition =
                    new Vector2(0f, -index * rowSpacing);
                button.GetComponentInChildren<TMP_Text>(true).text = Caption(rows[index]);
                button.onClick.AddListener(() => ChooseRow(captured));
                button.gameObject.SetActive(true);
                var node = button.GetComponent<NavigationNode>();
                node.SetGridPosition(index, 0);
                nodes.Add(node);
                rowButtons.Add(button);
                if (!initial && rows[index].State == StoryRowState.Unread) initial = node;
            }
            // Close is always a node, so an empty list can still be left.
            var closeNode = closeButton.GetComponent<NavigationNode>();
            closeNode.SetGridPosition(rows.Count, 0);
            nodes.Add(closeNode);
            if (emptyLabel) emptyLabel.SetActive(rows.Count == 0);
            listScope.SetNodes(nodes, initial ? initial : nodes[0]);
            shownRow = -2;
            ShowDetail(initial ? nodes.IndexOf(initial) : rows.Count > 0 ? 0 : -1);
        }

        private void ChooseRow(int index)
        {
            if (!IsOpen || navigation.ActiveScope != listScope ||
                index < 0 || index >= rows.Count) return;
            if (rows[index].CanRead) OpenReader(index);
        }

        private static string Caption(StoryRow row)
        {
            switch (row.State)
            {
                case StoryRowState.Unread: return "NEW  " + row.Title;
                case StoryRowState.Read: return row.Title;
                case StoryRowState.Locked: return row.Title + "  (잠김)";
                default: return "？？？";
            }
        }

        private void ShowDetail(int index)
        {
            shownRow = index;
            if (index < 0 || index >= rows.Count)
            {
                Set(detailTitle, string.Empty);
                Set(detailCharacters, string.Empty);
                Set(detailBody, string.Empty);
                return;
            }
            StoryRow row = rows[index];
            Set(detailTitle, row.Title ?? "？？？");
            Set(detailCharacters, row.CanRead ? row.Entry.Characters : string.Empty);
            switch (row.State)
            {
                case StoryRowState.Unread:
                    Set(detailBody, "아직 읽지 않은 이야기입니다.");
                    break;
                case StoryRowState.Read:
                    Set(detailBody, "읽은 이야기입니다. 다시 읽을 수 있습니다.");
                    break;
                case StoryRowState.Locked:
                    Set(detailBody, string.IsNullOrEmpty(row.Detail)
                        ? "잠겨 있습니다." : "열리는 조건: " + row.Detail);
                    break;
                case StoryRowState.Puzzle:
                    Set(detailBody, string.IsNullOrEmpty(row.Detail)
                        ? "잠겨 있습니다." : "힌트: " + row.Detail);
                    break;
                default:
                    Set(detailBody, "잠겨 있습니다.");
                    break;
            }
        }

        private void OpenReader(int index)
        {
            readerRow = index;
            page = 0;
            Set(readerError, string.Empty);
            readerPanel.SetActive(true);
            readerScope.BindController(navigation);
            RefreshPage();
            navigation.Push(readerScope);
        }

        private void RefreshPage()
        {
            StoryEntry entry = rows[readerRow].Entry;
            bool last = page >= entry.Paragraphs.Count - 1;
            Set(readerTitle, entry.Title);
            Set(readerBody, entry.Paragraphs[page]);
            Set(readerPage, (page + 1) + " / " + entry.Paragraphs.Count);
            Set(nextLabel, last ? "읽기 완료" : "다음");
            previousButton.interactable = page > 0;
        }

        private void PreviousPage()
        {
            if (!IsReading || page <= 0) return;
            page--;
            Set(readerError, string.Empty);
            RefreshPage();
            // Previous disables itself on the first page; keep a selection.
            if (page == 0) navigation.FocusActive();
        }

        private void NextPage()
        {
            if (!IsReading) return;
            StoryRow row = rows[readerRow];
            if (page < row.Entry.Paragraphs.Count - 1)
            {
                page++;
                RefreshPage();
                return;
            }
            // Read only once the save succeeds; a failure keeps the entry unread.
            if (row.State == StoryRowState.Unread)
            {
                string error = markRead(row.Entry.Id);
                if (error != null)
                {
                    Set(readerError, error);
                    return;
                }
            }
            CloseReader(true);
        }

        private void CloseReader(bool finished)
        {
            if (!IsReading) return;
            readerRow = -1;
            if (navigation.ActiveScope == readerScope) navigation.Pop();
            readerPanel.SetActive(false);
            if (readerOnly)
            {
                Close();
                return;
            }
            if (!finished) return;
            RebuildRows();
            navigation.FocusActive();
        }

        private static void Set(TMP_Text label, string text)
        {
            if (label) label.text = text;
        }
    }
}
