using System;

namespace REmind.Gameplay
{
    /// <summary>
    /// One row of the settings popup. Value rows change with left/right,
    /// action rows run on submit. The popup saves after either one.
    /// </summary>
    public sealed class SettingItem
    {
        public enum ItemKind { Value, Action }

        private readonly Func<string> valueText;
        private readonly Action<int> step;
        private readonly Action activate;
        private readonly Func<bool> isVisible;

        private SettingItem(string id, string category, string label,
            string description, ItemKind kind, Func<string> valueText,
            Action<int> step, Action activate, Func<bool> isVisible)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("A setting ID is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(category))
                throw new ArgumentException("A setting category is required.",
                    nameof(category));
            Id = id;
            Category = category;
            Label = label ?? id;
            Description = description ?? string.Empty;
            Kind = kind;
            this.valueText = valueText;
            this.step = step;
            this.activate = activate;
            this.isVisible = isVisible;
        }

        public string Id { get; }
        public string Category { get; }
        public string Label { get; }
        public string Description { get; }
        public ItemKind Kind { get; }
        public string ValueText => valueText?.Invoke() ?? string.Empty;
        public bool IsVisible => isVisible == null || isVisible();

        public static SettingItem Value(string id, string category,
            string label, string description, Func<string> valueText,
            Action<int> step, Func<bool> isVisible = null) =>
            new SettingItem(id, category, label, description, ItemKind.Value,
                valueText ?? throw new ArgumentNullException(nameof(valueText)),
                step ?? throw new ArgumentNullException(nameof(step)),
                null, isVisible);

        public static SettingItem Action(string id, string category,
            string label, string description, Action activate,
            Func<string> valueText = null, Func<bool> isVisible = null) =>
            new SettingItem(id, category, label, description, ItemKind.Action,
                valueText, null,
                activate ?? throw new ArgumentNullException(nameof(activate)),
                isVisible);

        /// <summary>Applies a left (-1) or right (+1) change. Returns false for action rows.</summary>
        public bool Step(int direction)
        {
            if (Kind != ItemKind.Value || direction == 0) return false;
            step(Math.Sign(direction));
            return true;
        }

        public bool Activate()
        {
            if (Kind == ItemKind.Action)
            {
                activate();
                return true;
            }
            return Step(1);
        }
    }
}
