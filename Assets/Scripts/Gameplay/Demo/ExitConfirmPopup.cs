using System;
using REmind.Common.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace REmind.Gameplay.Demo
{
    /// <summary>
    /// "Quit the game?" with Cancel (default) and Quit. Built in code so the Home
    /// layout stays untouched; the look is a placeholder until the layout is decided.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ExitConfirmPopup : MonoBehaviour
    {
        private static readonly Color Dim = new(0f, 0f, 0f, 0.6f);
        private static readonly Color PanelColor = new(0.055f, 0.075f, 0.14f, 0.96f);
        private static readonly Color ButtonColor = new(0.13f, 0.17f, 0.29f, 0.98f);
        private static readonly Color ButtonSelected = new(0.45f, 0.55f, 0.95f, 1f);

        private NavigationScope scope;
        private MenuNavigationController navigation;
        private Action confirmed;

        public bool IsOpen => navigation;
        public NavigationScope Scope => scope;

        public static ExitConfirmPopup Create(Canvas canvas, TMP_FontAsset font)
        {
            RectTransform root = Box(canvas.transform, "Exit Confirm", Dim);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var popup = root.gameObject.AddComponent<ExitConfirmPopup>();

            RectTransform panel = Box(root, "Panel", PanelColor);
            panel.sizeDelta = new Vector2(640f, 260f);
            Label(panel, "Message", "게임을 종료할까요?", font, 40f,
                new Vector2(0f, 50f), new Vector2(600f, 80f));
            NavigationNode cancel = popup.AddButton(panel, "Cancel", "취소", font,
                -150f, 0, popup.Close);
            NavigationNode quit = popup.AddButton(panel, "Quit", "종료", font,
                150f, 1, popup.Confirm);

            popup.scope = root.gameObject.AddComponent<NavigationScope>();
            popup.scope.SetNodes(new[] { cancel, quit }, cancel);
            popup.scope.SetCancelAction(popup.Close);
            root.gameObject.SetActive(false);
            return popup;
        }

        public bool Open(MenuNavigationController host, Action onConfirm)
        {
            if (IsOpen || !host) return false;
            navigation = host;
            confirmed = onConfirm;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            scope.BindController(host);
            host.Push(scope);
            return true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            MenuNavigationController host = navigation;
            navigation = null;
            confirmed = null;
            gameObject.SetActive(false);
            if (host.ActiveScope == scope) host.Pop();
        }

        private void Confirm()
        {
            Action action = confirmed;
            Close();
            action?.Invoke();
        }

        private NavigationNode AddButton(Transform parent, string objectName,
            string caption, TMP_FontAsset font, float x, int column, Action onClick)
        {
            RectTransform rect = Box(parent, objectName, ButtonColor);
            rect.anchoredPosition = new Vector2(x, -60f);
            rect.sizeDelta = new Vector2(240f, 72f);
            var button = rect.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = colors.selectedColor = ButtonSelected;
            button.colors = colors;
            button.onClick.AddListener(() => onClick());
            Label(rect, "Label", caption, font, 30f, Vector2.zero, rect.sizeDelta);
            var node = rect.gameObject.AddComponent<NavigationNode>();
            node.SetGridPosition(0, column);
            return node;
        }

        private static RectTransform Box(Transform parent, string objectName,
            Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return (RectTransform)go.transform;
        }

        private static void Label(Transform parent, string objectName, string text,
            TMP_FontAsset font, float size, Vector2 position, Vector2 area)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<TextMeshProUGUI>();
            if (font) label.font = font;
            label.text = text;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.rectTransform.anchoredPosition = position;
            label.rectTransform.sizeDelta = area;
        }
    }
}
