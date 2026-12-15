using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace REmind.Common.UI
{
    /// <summary>A serialized set of selectable controls on one screen or modal.</summary>
    [DisallowMultipleComponent]
    public sealed class NavigationScope : MonoBehaviour
    {
        [SerializeField] private MenuNavigationController controller;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private NavigationNode initialSelection;
        [SerializeField] private List<NavigationNode> nodes = new List<NavigationNode>();
        [SerializeField] private UnityEvent onCancel = new UnityEvent();

        // Runtime only: the owning screen registers these, the controller
        // dispatches them while this scope is the active one.
        private readonly Dictionary<MenuAction, Action> shortcuts =
            new Dictionary<MenuAction, Action>();

        public MenuNavigationController Controller => controller;
        public bool HasShortcuts => shortcuts.Count > 0;

        /// <summary>Handles a menu action while this scope is active. Null removes it.</summary>
        public void SetShortcut(MenuAction action, Action handler)
        {
            if (handler == null) shortcuts.Remove(action);
            else shortcuts[action] = handler;
        }

        internal bool InvokeShortcut(MenuAction action)
        {
            if (!shortcuts.TryGetValue(action, out Action handler)) return false;
            handler();
            return true;
        }

        public void BindController(MenuNavigationController value) =>
            controller = value;
        private Action cancelAction;

        public bool HasCancelAction => cancelAction != null ||
            onCancel.GetPersistentEventCount() > 0;

        /// <summary>Esc handler for scopes wired in code. Runs before the serialized onCancel.</summary>
        public void SetCancelAction(Action handler) => cancelAction = handler;
        public NavigationNode FirstAvailableNode
        {
            get
            {
                if (initialSelection && initialSelection.IsAvailable)
                    return initialSelection;
                foreach (var node in nodes)
                    if (node && node.IsAvailable) return node;
                return null;
            }
        }

        private void Awake()
        {
            RebuildNavigation();
        }

        public void RebuildNavigation()
        {
            foreach (var node in nodes)
            {
                if (!node) continue;
                node.Bind(this);
                var selectable = node.Selectable;
                if (!selectable) continue;
                var navigation = selectable.navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnUp = Resolve(node, -1, 0, node.Up);
                navigation.selectOnDown = Resolve(node, 1, 0, node.Down);
                navigation.selectOnLeft = Resolve(node, 0, -1, node.Left);
                navigation.selectOnRight = Resolve(node, 0, 1, node.Right);
                selectable.navigation = navigation;
            }
        }

        /// <summary>For scopes whose controls are generated at runtime.</summary>
        public void SetNodes(IEnumerable<NavigationNode> value,
            NavigationNode initial)
        {
            nodes.Clear();
            if (value != null) nodes.AddRange(value);
            initialSelection = initial;
            RebuildNavigation();
        }

        public NavigationNode FindNode(GameObject selected)
        {
            foreach (var node in nodes)
                if (node && node.gameObject == selected) return node;
            return null;
        }

        public void SetNavigationActive(bool active)
        {
            if (canvasGroup)
            {
                canvasGroup.interactable = active;
                canvasGroup.blocksRaycasts = active;
            }
            // Awake can run before the child selectables become available.
            if (active) RebuildNavigation();
        }

        public void InvokeCancel()
        {
            cancelAction?.Invoke();
            onCancel.Invoke();
        }

        private Selectable Resolve(NavigationNode source, int rowStep,
            int columnStep, NavigationNode explicitNode)
        {
            if (explicitNode)
                return nodes.Contains(explicitNode) ? explicitNode.Selectable : null;
            NavigationNode best = null;
            int bestDistance = int.MaxValue;
            foreach (var candidate in nodes)
            {
                if (!candidate || candidate == source ||
                    !candidate.IsAvailable) continue;
                int deltaRow = candidate.Row - source.Row;
                int deltaColumn = candidate.Column - source.Column;
                int distance = rowStep != 0 ? deltaRow * rowStep :
                    deltaColumn * columnStep;
                if (distance <= 0 ||
                    (rowStep != 0 ? deltaColumn != 0 : deltaRow != 0) ||
                    distance >= bestDistance) continue;
                best = candidate;
                bestDistance = distance;
            }
            return best ? best.Selectable : null;
        }
    }
}
