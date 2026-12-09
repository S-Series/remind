using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace REmind.Gameplay
{
    /// <summary>
    /// One generated settings row. Left/right change a value row in place so
    /// up/down stay free for moving between rows.
    /// </summary>
    public sealed class SettingsRowView : Selectable, ISubmitHandler,
        IPointerClickHandler
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text value;
        [SerializeField] private Button decrease;
        [SerializeField] private Button increase;

        private Action<SettingsRowView, int> stepped;
        private Action<SettingsRowView> submitted;
        private Action<SettingsRowView> focused;

        public SettingItem Item { get; private set; }

        public void Bind(SettingItem item, Action<SettingsRowView, int> onStep,
            Action<SettingsRowView> onSubmit, Action<SettingsRowView> onFocus)
        {
            Item = item ?? throw new ArgumentNullException(nameof(item));
            stepped = onStep;
            submitted = onSubmit;
            focused = onFocus;
            bool isValue = item.Kind == SettingItem.ItemKind.Value;
            BindArrow(decrease, isValue, -1);
            BindArrow(increase, isValue, 1);
            Refresh();
        }

        public void Refresh()
        {
            if (Item == null) return;
            if (label) label.text = Item.Label;
            if (value) value.text = Item.ValueText;
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (Item != null && Item.Kind == SettingItem.ItemKind.Value &&
                (eventData.moveDir == MoveDirection.Left ||
                 eventData.moveDir == MoveDirection.Right))
            {
                stepped?.Invoke(this,
                    eventData.moveDir == MoveDirection.Left ? -1 : 1);
                eventData.Use();
                return;
            }
            base.OnMove(eventData);
        }

        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            focused?.Invoke(this);
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (IsActive() && IsInteractable()) submitted?.Invoke(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // Value rows change through their arrows; a body click only focuses.
            if (eventData.button == PointerEventData.InputButton.Left &&
                Item != null && Item.Kind == SettingItem.ItemKind.Action &&
                IsActive() && IsInteractable())
                submitted?.Invoke(this);
        }

        private void BindArrow(Button arrow, bool visible, int direction)
        {
            if (!arrow) return;
            arrow.gameObject.SetActive(visible);
            arrow.onClick.RemoveAllListeners();
            // Arrows are pointer-only; keyboard focus stays on the row node.
            arrow.navigation = new Navigation { mode = Navigation.Mode.None };
            arrow.onClick.AddListener(() =>
            {
                stepped?.Invoke(this, direction);
                if (EventSystem.current)
                    EventSystem.current.SetSelectedGameObject(gameObject);
            });
        }
    }
}
