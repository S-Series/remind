using REmind.Common.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace REmind.Gameplay.Demo
{
    /// <summary>Scene-owned notice modal. Content and access decisions belong to its caller.</summary>
    [DisallowMultipleComponent]
    public sealed class GameNoticePopupController : MonoBehaviour
    {
        [SerializeField] private MenuNavigationController navigation;
        [SerializeField] private NavigationScope scope;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private ScrollRect bodyScroll;

        private EventSystem events;
        private GameObject previousSelection;
        private bool opened;
        private bool closing;
        private bool startedEmptyStack;
        private int openedFrame;
        private int closedFrame = int.MinValue;

        public bool IsOpen => opened && gameObject.activeInHierarchy;
        public bool BlocksInput => IsOpen || closedFrame == Time.frameCount;

        private void Awake()
        {
            if (confirmButton) confirmButton.onClick.AddListener(Close);
        }

        public void Show(string title, string message)
        {
            if (titleText) titleText.text = title ?? string.Empty;
            if (bodyText) bodyText.text = message ?? string.Empty;
            if (opened)
            {
                ResetScroll();
                return;
            }

            events = EventSystem.current;
            previousSelection = events ? events.currentSelectedGameObject : null;
            opened = true;
            closing = false;
            openedFrame = Time.frameCount;
            startedEmptyStack = navigation && !navigation.ActiveScope;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (confirmButton) confirmButton.interactable = true;
            if (navigation && scope)
            {
                scope.BindController(navigation);
                navigation.Push(scope);
            }
            if (events && confirmButton)
                events.SetSelectedGameObject(confirmButton.gameObject);
            ResetScroll();
        }

        private void ResetScroll()
        {
            if (!bodyScroll) return;
            if (bodyScroll.content) LayoutRebuilder.ForceRebuildLayoutImmediate(bodyScroll.content);
            bodyScroll.StopMovement();
            bodyScroll.verticalNormalizedPosition = 1f;
        }

        private void Update()
        {
            if (!opened || closing || Time.frameCount == openedFrame) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame ||
                    keyboard.numpadEnterKey.wasPressedThisFrame ||
                    keyboard.escapeKey.wasPressedThisFrame))
                Close();
        }

        public void Close()
        {
            // The key that opens a notice can also reach the UI submit/cancel handler.
            if (!opened || closing || Time.frameCount == openedFrame) return;
            closing = true;
            if (confirmButton) confirmButton.interactable = false;
        }

        private void LateUpdate()
        {
            if (!closing) return;
            ReleaseModal();
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (opened) ReleaseModal();
        }

        private void ReleaseModal()
        {
            opened = closing = false;
            closedFrame = Time.frameCount;
            if (navigation && scope && navigation.ActiveScope == scope)
            {
                if (startedEmptyStack) navigation.Clear();
                else navigation.Pop();
            }
            // Restore after EventSystem.Update so submit cannot reach the background this frame.
            if (events && previousSelection && previousSelection.activeInHierarchy)
            {
                Selectable selectable = previousSelection.GetComponent<Selectable>();
                if (!selectable || selectable.IsInteractable())
                    events.SetSelectedGameObject(previousSelection);
            }
            previousSelection = null;
            events = null;
        }
    }
}
