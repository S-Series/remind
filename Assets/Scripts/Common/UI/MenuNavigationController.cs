using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace REmind.Common.UI
{
    /// <summary>Owns the active menu scope and restores focus after a modal closes.</summary>
    [DisallowMultipleComponent]
    public sealed class MenuNavigationController : MonoBehaviour
    {
        [SerializeField] private EventSystem eventSystem;
        [SerializeField] private NavigationScope initialScope;

        private readonly List<NavigationScope> scopes = new List<NavigationScope>();
        private readonly List<NavigationNode> savedSelections = new List<NavigationNode>();

        public NavigationScope ActiveScope => scopes.Count == 0 ? null : scopes[scopes.Count - 1];

        // The serialized reference can be empty or destroyed when this controller
        // outlives a scene (the persistent settings popup), so resolve it late.
        private EventSystem Events => eventSystem ? eventSystem
            : eventSystem = EventSystem.current;

        private void Start()
        {
            if (initialScope)
                ShowRoot(initialScope);
        }

        public void ShowRoot(NavigationScope scope)
        {
            if (!scope) return;
            for (int i = scopes.Count - 1; i >= 0; i--)
                scopes[i].SetNavigationActive(false);
            scopes.Clear();
            savedSelections.Clear();
            scopes.Add(scope);
            savedSelections.Add(null);
            scope.SetNavigationActive(true);
            Select(scope.FirstAvailableNode);
        }

        public void Push(NavigationScope scope)
        {
            if (!scope || scopes.Contains(scope)) return;
            var previous = ActiveScope;
            if (previous)
            {
                savedSelections[savedSelections.Count - 1] = previous.FindNode(
                    Events ? Events.currentSelectedGameObject : null);
                previous.SetNavigationActive(false);
            }
            scopes.Add(scope);
            savedSelections.Add(null);
            scope.SetNavigationActive(true);
            Select(scope.FirstAvailableNode);
        }

        public void Pop()
        {
            if (scopes.Count <= 1) return;
            ActiveScope.SetNavigationActive(false);
            scopes.RemoveAt(scopes.Count - 1);
            savedSelections.RemoveAt(savedSelections.Count - 1);
            var restored = ActiveScope;
            restored.SetNavigationActive(true);
            var saved = savedSelections[savedSelections.Count - 1];
            Select(saved && saved.IsAvailable ? saved : restored.FirstAvailableNode);
        }

        public void Clear()
        {
            for (int i = scopes.Count - 1; i >= 0; i--)
                scopes[i].SetNavigationActive(false);
            scopes.Clear();
            savedSelections.Clear();
            if (Events)
                Events.SetSelectedGameObject(null);
        }

        public void FocusActive()
        {
            if (ActiveScope) Select(ActiveScope.FirstAvailableNode);
        }

        internal void SelectFromPointer(NavigationNode node)
        {
            if (node && node.Scope == ActiveScope && node.IsAvailable)
                Select(node);
        }

        internal void HandleCancel(NavigationNode node)
        {
            if (!node || node.Scope != ActiveScope) return;
            if (ActiveScope.HasCancelAction)
                ActiveScope.InvokeCancel();
            else
                Pop();
        }

        private void Select(NavigationNode node)
        {
            if (Events && node && node.IsAvailable)
                Events.SetSelectedGameObject(node.gameObject);
        }
    }
}
