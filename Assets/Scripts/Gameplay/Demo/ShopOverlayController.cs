using System;
using System.Collections.Generic;
using REmind.Charting;
using REmind.Common.UI;
using REmind.Gameplay.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace REmind.Gameplay.Demo
{
    /// <summary>
    /// Song shop, opened over Home or Music Select. It shows the items it is
    /// given and asks before buying; prices and saving belong to the caller.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShopOverlayController : MonoBehaviour
    {
        [Header("List")]
        [SerializeField] private NavigationScope listScope;
        [SerializeField] private RectTransform rowContainer;
        [SerializeField] private Button rowTemplate;
        [SerializeField] private float rowSpacing = 64f;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text balanceLabel;
        [SerializeField] private TMP_Text detailTitle;
        [SerializeField] private TMP_Text detailArtist;
        [SerializeField] private TMP_Text detailPrice;
        [SerializeField] private TMP_Text detailStatus;
        [SerializeField] private GameObject emptyLabel;
        [Header("Confirm")]
        [SerializeField] private GameObject confirmPanel;
        [SerializeField] private NavigationScope confirmScope;
        [SerializeField] private TMP_Text confirmMessage;
        [SerializeField] private Button confirmCancel;
        [SerializeField] private Button confirmBuy;

        private readonly List<Button> rowButtons = new List<Button>();
        private List<ShopSongItem> items = new List<ShopSongItem>();
        private MenuNavigationController navigation;
        private Func<List<ShopSongItem>> itemSource;
        private Func<string> balanceSource;
        private Func<ProductPrice, string> priceText;
        private Func<SongContent, string> purchase;
        private Action closed;
        private int shownRow = -1;
        private int confirmRow = -1;
        private bool wired;

        public bool IsOpen => navigation;
        public bool IsConfirming => IsOpen && confirmRow >= 0;
        public NavigationScope ListScope => listScope;
        public NavigationScope ConfirmScope => confirmScope;

        /// <param name="balance">The balance line, such as "일반 재화  3    유료 재화  1".</param>
        /// <param name="describePrice">A price as text, such as "일반 재화 1 + 유료 재화 1".</param>
        /// <param name="buy">Returns null when bought and saved, or the message to show.</param>
        /// <param name="focusMusicId">Row to select first, when it is listed.</param>
        public bool Open(MenuNavigationController host, Func<List<ShopSongItem>> source,
            Func<string> balance, Func<ProductPrice, string> describePrice,
            Func<SongContent, string> buy, string focusMusicId, Action onClosed)
        {
            if (IsOpen || !host || source == null || balance == null ||
                describePrice == null || buy == null)
                return false;
            // The overlay starts inactive, so Awake cannot do this.
            if (!wired)
            {
                wired = true;
                closeButton.onClick.AddListener(Close);
                confirmCancel.onClick.AddListener(CloseConfirm);
                confirmBuy.onClick.AddListener(Buy);
                listScope.SetCancelAction(Close);
                confirmScope.SetCancelAction(CloseConfirm);
            }
            navigation = host;
            itemSource = source;
            balanceSource = balance;
            priceText = describePrice;
            purchase = buy;
            closed = onClosed;
            confirmRow = -1;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            confirmPanel.SetActive(false);
            RebuildRows(focusMusicId);
            listScope.BindController(host);
            host.Push(listScope);
            return true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            MenuNavigationController host = navigation;
            if (host.ActiveScope == confirmScope) host.Pop();
            navigation = null;
            confirmRow = -1;
            confirmPanel.SetActive(false);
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
            confirmRow = -1;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen || navigation.ActiveScope != listScope) return;
            EventSystem events = EventSystem.current;
            GameObject selected = events ? events.currentSelectedGameObject : null;
            int index = selected
                ? rowButtons.FindIndex(button => button.gameObject == selected) : -1;
            if (index != shownRow) ShowDetail(index, null);
        }

        private void RebuildRows(string focusMusicId)
        {
            foreach (Button button in rowButtons)
            {
                if (!button) continue;
                // EditMode tests drive this overlay too.
                if (Application.isPlaying) Destroy(button.gameObject);
                else DestroyImmediate(button.gameObject);
            }
            rowButtons.Clear();
            items = itemSource() ?? new List<ShopSongItem>();
            if (balanceLabel)
                balanceLabel.text = balanceSource();
            var nodes = new List<NavigationNode>();
            int focus = -1;
            for (int index = 0; index < items.Count; index++)
            {
                int captured = index;
                ShopSongItem item = items[index];
                Button button = Instantiate(rowTemplate, rowContainer);
                button.name = "Shop Row " + index;
                ((RectTransform)button.transform).anchoredPosition =
                    new Vector2(0f, -index * rowSpacing);
                button.GetComponentInChildren<TMP_Text>(true).text = item.Song.Title +
                    (item.Owned ? "    보유 중" : "    " + priceText(item.Price));
                button.onClick.AddListener(() => ChooseRow(captured));
                button.gameObject.SetActive(true);
                var node = button.GetComponent<NavigationNode>();
                node.SetGridPosition(index, 0);
                nodes.Add(node);
                rowButtons.Add(button);
                if (string.Equals(item.Song.MusicId, focusMusicId,
                        StringComparison.Ordinal)) focus = index;
            }
            // Close is always a node, so an empty shop can still be left.
            var closeNode = closeButton.GetComponent<NavigationNode>();
            closeNode.SetGridPosition(items.Count, 0);
            nodes.Add(closeNode);
            if (emptyLabel) emptyLabel.SetActive(items.Count == 0);
            if (focus < 0 && items.Count > 0) focus = 0;
            listScope.SetNodes(nodes, nodes[focus < 0 ? 0 : focus]);
            ShowDetail(focus, null);
        }

        private void ChooseRow(int index)
        {
            if (!IsOpen || navigation.ActiveScope != listScope ||
                index < 0 || index >= items.Count) return;
            ShopSongItem item = items[index];
            if (item.Owned)
            {
                ShowDetail(index, "이미 보유한 곡입니다.");
                return;
            }
            if (!item.CanAfford)
            {
                ShowDetail(index, "재화가 부족합니다. (보유 " + balanceSource() +
                    " / 필요 " + priceText(item.Price) + ")");
                return;
            }
            confirmRow = index;
            confirmMessage.text = "「" + item.Song.Title + "」을(를) " +
                priceText(item.Price) + "(으)로 구매할까요?";
            confirmPanel.SetActive(true);
            confirmScope.BindController(navigation);
            navigation.Push(confirmScope);
        }

        private void CloseConfirm()
        {
            if (!IsConfirming) return;
            confirmRow = -1;
            if (navigation.ActiveScope == confirmScope) navigation.Pop();
            confirmPanel.SetActive(false);
        }

        private void Buy()
        {
            if (!IsConfirming) return;
            int index = confirmRow;
            SongContent song = items[index].Song;
            CloseConfirm();
            string error = purchase(song);
            RebuildRows(song.MusicId);
            navigation.FocusActive();
            ShowDetail(index < items.Count ? index : -1, error ?? "구매했습니다.");
        }

        private void ShowDetail(int index, string status)
        {
            shownRow = index;
            if (index < 0 || index >= items.Count)
            {
                Set(detailTitle, string.Empty);
                Set(detailArtist, string.Empty);
                Set(detailPrice, string.Empty);
                Set(detailStatus, status ?? string.Empty);
                return;
            }
            ShopSongItem item = items[index];
            Set(detailTitle, item.Song.Title);
            Set(detailArtist, item.Song.Artist);
            Set(detailPrice, priceText(item.Price));
            Set(detailStatus, status ?? (item.Owned ? "보유 중"
                : item.CanAfford ? "구매할 수 있습니다." : "재화가 부족합니다."));
        }

        private static void Set(TMP_Text label, string text)
        {
            if (label) label.text = text;
        }
    }
}
