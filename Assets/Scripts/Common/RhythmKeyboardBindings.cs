namespace REmind.Common
{
    public static class RhythmKeyboardBindings
    {
        private static readonly string[] paths =
        {
            "<Keyboard>/z", "<Keyboard>/x", "<Keyboard>/c", "<Keyboard>/v",
            "<Keyboard>/m", "<Keyboard>/comma", "<Keyboard>/period", "<Keyboard>/slash",
            "<Keyboard>/leftShift", "<Keyboard>/rightShift"
        };

        public const int LaneCount = 10;

        public static string GetDefault(int lane) => paths[lane];

        public static string[] CopyDefaults() => (string[])paths.Clone();
    }
}
