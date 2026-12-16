using System.IO;
using REmind.Gameplay;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Deletes this machine's local player files so a test can start from a
/// first-launch state. The folder is shared with a Game build installed on
/// the same machine, so that build starts fresh too.
/// </summary>
public static class PlayerDataResetMenu
{
    private const string ResetSaveMenu = "REmind/Player Data/Reset Play Save (All Progress)";
    private const string ResetSettingsMenu = "REmind/Player Data/Reset Player Settings";
    private const string OpenFolderMenu = "REmind/Player Data/Open Save Folder";

    [MenuItem(ResetSaveMenu)]
    private static void ResetSave() => Reset(LocalPlayerDataStore.DefaultFileName,
        "\ud50c\ub808\uc774 \uc800\uc7a5 \ucd08\uae30\ud654",
        "\uae30\ub85d, \uad6c\ub9e4, \ud574\uae08, \uce90\ub9ad\ud130, \uc7ac\ud654, \uc2a4\ud1a0\ub9ac, \uc2e4\ud328 \ud69f\uc218\uac00 \ubaa8\ub450 \uc9c0\uc6cc\uc9d1\ub2c8\ub2e4. \ubc31\uc5c5 \ud30c\uc77c\ub3c4 \uac19\uc774 \uc9c0\uc6b0\uba70 \ub418\ub3cc\ub9b4 \uc218 \uc5c6\uc2b5\ub2c8\ub2e4.");

    [MenuItem(ResetSettingsMenu)]
    private static void ResetSettings() => Reset(LocalFileGameSettingsStorage.DefaultFileName,
        "\ud50c\ub808\uc774\uc5b4 \uc124\uc815 \ucd08\uae30\ud654",
        "\ud0a4 \uc124\uc815, \uc74c\ub7c9, \uc624\ud504\uc14b \ub4f1 \uc124\uc815\uc774 \uae30\ubcf8\uac12\uc73c\ub85c \ub3cc\uc544\uac11\ub2c8\ub2e4. \ubc31\uc5c5 \ud30c\uc77c\ub3c4 \uac19\uc774 \uc9c0\uc6b0\uba70 \ub418\ub3cc\ub9b4 \uc218 \uc5c6\uc2b5\ub2c8\ub2e4.");

    // A running game holds the data in memory and would write it back.
    [MenuItem(ResetSaveMenu, true)]
    [MenuItem(ResetSettingsMenu, true)]
    private static bool CanReset() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem(OpenFolderMenu)]
    private static void OpenFolder() =>
        EditorUtility.RevealInFinder(Application.persistentDataPath);

    private static void Reset(string fileName, string title, string message)
    {
        string path = Path.Combine(Application.persistentDataPath, fileName);
        if (!EditorUtility.DisplayDialog(title, message + "\n\n" + path,
                "\uc9c0\uc6b0\uae30", "\ucde8\uc18c"))
            return;
        Debug.Log(title + ": " + DeleteFiles(path) + " file(s) deleted at " + path);
    }

    /// <summary>Deletes the file with its backup and half-written copy. Returns how many existed.</summary>
    public static int DeleteFiles(string path)
    {
        int deleted = 0;
        foreach (string file in new[] { path, path + ".bak", path + ".tmp" })
        {
            if (!File.Exists(file)) continue;
            File.Delete(file);
            deleted++;
        }
        return deleted;
    }
}
