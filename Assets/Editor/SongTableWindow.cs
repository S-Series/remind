using System;
using System.Collections.Generic;
using REmind.Charting;
using REmind.Gameplay.Demo;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Every SongData asset in one table, so levels, prices and access settings can
/// be compared and edited side by side. Values that come from the .rd files
/// (which charts exist, author, BPM) are shown but cannot be edited here.
/// </summary>
public sealed class SongTableWindow : EditorWindow
{
    private const string MusicFolder = "Assets/Data/Music";
    private const float Pad = 4f;
    private const float IdWidth = 150f, TitleWidth = 170f, ArtistWidth = 130f, StatusWidth = 60f,
        SeasonWidth = 50f, HiddenWidth = 90f, HintWidth = 140f, BuyWidth = 34f, PriceWidth = 50f,
        ChartWidth = 150f, ModeWidth = 58f;
    private const float TotalWidth = Pad + IdWidth + TitleWidth + ArtistWidth + StatusWidth +
        SeasonWidth + HiddenWidth + HintWidth + BuyWidth + PriceWidth + Pad * 9 +
        (ChartWidth + Pad) * SongChartFiles.Count;

    private readonly List<SerializedObject> songs = new List<SerializedObject>();
    private Vector2 scroll;
    private string search = string.Empty;
    private string rebuildError;

    [MenuItem("REmind/Music/Song Table")]
    private static void Open() => GetWindow<SongTableWindow>("Song Table");

    private void OnEnable()
    {
        Undo.undoRedoPerformed += Repaint;
        Reload();
    }

    private void OnDisable() => Undo.undoRedoPerformed -= Repaint;

    private void OnProjectChange()
    {
        Reload();
        Repaint();
    }

    private void Reload()
    {
        songs.Clear();
        if (!AssetDatabase.IsValidFolder(MusicFolder)) return;
        foreach (string guid in AssetDatabase.FindAssets("t:SongDataAsset", new[] { MusicFolder }))
        {
            var asset = AssetDatabase.LoadAssetAtPath<SongDataAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset) songs.Add(new SerializedObject(asset));
        }
        songs.Sort((a, b) => string.CompareOrdinal(
            ((SongDataAsset)a.targetObject).MusicId, ((SongDataAsset)b.targetObject).MusicId));
    }

    private void OnGUI()
    {
        // A deleted asset leaves a dead SerializedObject behind.
        foreach (SerializedObject song in songs)
            if (!song.targetObject) { Reload(); break; }

        int unsaved = 0;
        foreach (SerializedObject song in songs)
            if (EditorUtility.IsDirty(song.targetObject)) unsaved++;

        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField,
                GUILayout.Width(220f));
            GUILayout.FlexibleSpace();
            GUILayout.Label(songs.Count + " songs" + (unsaved > 0 ? ", " + unsaved + " unsaved" : string.Empty),
                EditorStyles.miniLabel);
            if (GUILayout.Button(new GUIContent("Save and Rebuild Catalog",
                    "Writes the changed SongData assets, then runs REmind/Music/Rebuild Catalog."),
                    EditorStyles.toolbarButton))
                SaveAndRebuild();
        }
        if (!string.IsNullOrEmpty(rebuildError))
            EditorGUILayout.HelpBox("Catalog rebuild failed, so the game still uses the previous " +
                "catalog: " + rebuildError, MessageType.Error);

        scroll = EditorGUILayout.BeginScrollView(scroll);
        DrawHeader();
        int shown = 0;
        foreach (SerializedObject song in songs)
            if (Matches(song)) DrawRow(song, shown++);
        EditorGUILayout.EndScrollView();
    }

    private void SaveAndRebuild()
    {
        rebuildError = null;
        GUI.FocusControl(null);
        AssetDatabase.SaveAssets();
        try { MusicCatalogBuilder.Rebuild(); }
        catch (Exception exception)
        {
            rebuildError = exception.Message;
            MusicCatalogPlayGuard.RecordFailure(exception.Message);
            Debug.LogException(exception);
        }
        Reload();
    }

    private bool Matches(SerializedObject song)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        string text = search.Trim();
        return Contains(song, "musicId", text) || Contains(song, "title", text) ||
            Contains(song, "artist", text);
    }

    private static bool Contains(SerializedObject song, string field, string text) =>
        (song.FindProperty(field).stringValue ?? string.Empty)
            .IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;

    private static Rect Cell(ref float x, float y, float width)
    {
        var rect = new Rect(x, y, width, EditorGUIUtility.singleLineHeight);
        x += width + Pad;
        return rect;
    }

    private static void DrawHeader()
    {
        float line = EditorGUIUtility.singleLineHeight;
        Rect row = GUILayoutUtility.GetRect(TotalWidth, TotalWidth, line + 4f, line + 4f);
        float x = row.x + Pad, y = row.y + 2f;
        GUIStyle style = EditorStyles.miniBoldLabel;
        GUI.Label(Cell(ref x, y, IdWidth), "Music ID", style);
        GUI.Label(Cell(ref x, y, TitleWidth), "Title", style);
        GUI.Label(Cell(ref x, y, ArtistWidth), "Artist", style);
        GUI.Label(Cell(ref x, y, StatusWidth), new GUIContent("Status",
            "draft = left out of the catalog. Anything else is listed."), style);
        GUI.Label(Cell(ref x, y, SeasonWidth), "Season", style);
        GUI.Label(Cell(ref x, y, HiddenWidth), "Hidden", style);
        GUI.Label(Cell(ref x, y, HintWidth), new GUIContent("Unlock Hint",
            "Shown for a locked Puzzle song."), style);
        GUI.Label(Cell(ref x, y, BuyWidth), new GUIContent("Buy",
            "Requires Purchase: the song must be bought in the shop."), style);
        GUI.Label(Cell(ref x, y, PriceWidth), new GUIContent("Price",
            "Shop price in memory fragments. Only used when Buy is on."), style);
        for (int index = 0; index < SongChartFiles.Count; index++)
            GUI.Label(Cell(ref x, y, ChartWidth), new GUIContent(
                SongChartFiles.GetDifficultyId(index).ToUpperInvariant() + " level",
                "Number (1-20 and one decimal, '-' = not decided) or free text."), style);
    }

    private static void DrawRow(SerializedObject song, int rowIndex)
    {
        song.Update();
        float line = EditorGUIUtility.singleLineHeight;
        float height = line * 2f + 6f;
        Rect row = GUILayoutUtility.GetRect(TotalWidth, TotalWidth, height, height);
        if (rowIndex % 2 == 1) EditorGUI.DrawRect(row, new Color(0.5f, 0.5f, 0.5f, 0.08f));
        float x = row.x + Pad, y = row.y + 2f;

        UnityEngine.Object target = song.targetObject;
        // Changing a musicId breaks saves, so it is only a link to the asset here.
        if (GUI.Button(Cell(ref x, y, IdWidth), new GUIContent(
                (EditorUtility.IsDirty(target) ? "* " : string.Empty) +
                song.FindProperty("musicId").stringValue, "Select this SongData asset."),
                EditorStyles.label))
        {
            Selection.activeObject = target;
            EditorGUIUtility.PingObject(target);
        }
        Field(song, "title", Cell(ref x, y, TitleWidth));
        Field(song, "artist", Cell(ref x, y, ArtistWidth));
        Field(song, "metadataStatus", Cell(ref x, y, StatusWidth));
        Field(song, "songSeason", Cell(ref x, y, SeasonWidth));
        Field(song, "hiddenType", Cell(ref x, y, HiddenWidth));
        Field(song, "unlockHint", Cell(ref x, y, HintWidth));
        SerializedProperty requiresPurchase = song.FindProperty("requiresPurchase");
        EditorGUI.PropertyField(Cell(ref x, y, BuyWidth), requiresPurchase, GUIContent.none);
        using (new EditorGUI.DisabledScope(!requiresPurchase.boolValue))
            Field(song, "purchasePrice", Cell(ref x, y, PriceWidth));

        SerializedProperty charts = song.FindProperty("charts");
        for (int index = 0; index < SongChartFiles.Count; index++)
        {
            Rect cell = Cell(ref x, y, ChartWidth);
            SerializedProperty chart = FindChart(charts, SongChartFiles.GetDifficultyId(index));
            if (chart == null)
            {
                using (new EditorGUI.DisabledScope(true))
                    EditorGUI.LabelField(cell, new GUIContent("-", "No chart listed. Charts are " +
                        "read from the folder's .rd files when the catalog is rebuilt; draft " +
                        "songs are skipped."));
                continue;
            }
            DrawLevel(cell, chart);
            using (new EditorGUI.DisabledScope(true))
                EditorGUI.LabelField(new Rect(cell.x, cell.y + line + 1f, cell.width, line),
                    FromChartFile(chart), EditorStyles.miniLabel);
        }
        song.ApplyModifiedProperties();
    }

    private static void Field(SerializedObject song, string name, Rect rect) =>
        EditorGUI.PropertyField(rect, song.FindProperty(name), GUIContent.none);

    private static SerializedProperty FindChart(SerializedProperty charts, string difficultyId)
    {
        for (int index = 0; index < charts.arraySize; index++)
        {
            SerializedProperty chart = charts.GetArrayElementAtIndex(index);
            if (chart.FindPropertyRelative("difficultyId").stringValue == difficultyId) return chart;
        }
        return null;
    }

    private static void DrawLevel(Rect cell, SerializedProperty chart)
    {
        SerializedProperty mode = chart.FindPropertyRelative("levelMode");
        EditorGUI.PropertyField(new Rect(cell.x, cell.y, ModeWidth, cell.height), mode, GUIContent.none);
        var rest = new Rect(cell.x + ModeWidth + 2f, cell.y, cell.width - ModeWidth - 2f, cell.height);
        if (mode.enumValueIndex == (int)SongLevelMode.Text)
        {
            EditorGUI.PropertyField(rest, chart.FindPropertyRelative("levelText"), GUIContent.none);
            return;
        }
        float half = (rest.width - 2f) * 0.5f;
        SongChartInfoDrawer.Popup(new Rect(rest.x, rest.y, half, rest.height),
            chart.FindPropertyRelative("levelWhole"), SongChartInfoDrawer.WholeLabels);
        SongChartInfoDrawer.Popup(new Rect(rest.x + half + 2f, rest.y, half, rest.height),
            chart.FindPropertyRelative("levelDecimal"), SongChartInfoDrawer.DecimalLabels);
    }

    private static GUIContent FromChartFile(SerializedProperty chart)
    {
        double bpmMin = chart.FindPropertyRelative("bpmMin").doubleValue;
        double bpmMax = chart.FindPropertyRelative("bpmMax").doubleValue;
        string extraName = chart.FindPropertyRelative("extraName").stringValue;
        string text = chart.FindPropertyRelative("author").stringValue + "  BPM " +
            (bpmMin == bpmMax ? bpmMin.ToString("0.##")
                : bpmMin.ToString("0.##") + "-" + bpmMax.ToString("0.##"));
        if (!string.IsNullOrEmpty(extraName)) text = extraName + "  " + text;
        return new GUIContent(text, "From the .rd file: " + text);
    }
}
