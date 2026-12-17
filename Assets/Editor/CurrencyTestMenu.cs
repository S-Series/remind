using REmind.Gameplay;
using UnityEditor;

/// <summary>Test help: the paid currency has no way in through play yet.</summary>
public static class CurrencyTestMenu
{
    [MenuItem("ReMind/Test/Grant Paid Currency +1")]
    private static void GrantPaid() => AppRoot.Current.GrantItemForTest(
        LocalPlayerDataStore.PaidCurrencyItemId, 1L);

    [MenuItem("ReMind/Test/Grant Regular Currency +1")]
    private static void GrantRegular() => AppRoot.Current.GrantItemForTest(
        LocalPlayerDataStore.RegularCurrencyItemId, 1L);

    // Needs the loaded save, which exists only while the game is playing.
    [MenuItem("ReMind/Test/Grant Paid Currency +1", true)]
    [MenuItem("ReMind/Test/Grant Regular Currency +1", true)]
    private static bool CanGrant() => EditorApplication.isPlaying && AppRoot.Current;
}
