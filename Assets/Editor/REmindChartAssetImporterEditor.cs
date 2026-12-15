using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using REmind.Charting;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

/// <summary>
/// Edits a few header values of a .rd chart from the Inspector. Note rows are
/// never rewritten: only the named header keys change, and the file goes through
/// the normal chart save (validation and .rd.bak).
/// </summary>
[CustomEditor(typeof(REmindChartAssetImporter)), CanEditMultipleObjects]
public sealed class REmindChartAssetImporterEditor : ScriptedImporterEditor
{
    private static readonly string[] Keys = { "musicId", "author", "extraName", "jacketFile", "baseBpm", "musicStartCorrectionMs" };
    private static readonly string[] Labels = { "Music ID", "Author", "Extra Name", "Jacket File", "Base BPM", "Music Start Correction (ms)" };
    private const int FirstTimingKey = 4;

    private readonly string[] values = new string[Keys.Length];
    private readonly bool[] mixed = new bool[Keys.Length];
    private readonly bool[] changed = new bool[Keys.Length];
    private string message;
    private MessageType messageType;

    protected override bool needsApplyRevert => false;

    public override void OnEnable()
    {
        base.OnEnable();
        Read();
    }

    private void Read()
    {
        Array.Clear(changed, 0, changed.Length);
        for (int key = 0; key < Keys.Length; key++) { values[key] = null; mixed[key] = false; }
        try
        {
            foreach (UnityEngine.Object item in targets)
            {
                JObject chart = Load(((AssetImporter)item).assetPath);
                for (int key = 0; key < Keys.Length; key++)
                {
                    string value = (string)chart[Keys[key]] ?? string.Empty;
                    if (values[key] == null) values[key] = value;
                    else if (values[key] != value) mixed[key] = true;
                }
            }
        }
        catch (Exception exception)
        {
            message = "Could not read the chart: " + exception.Message;
            messageType = MessageType.Error;
        }
    }

    public override void OnInspectorGUI()
    {
        EditorGUILayout.LabelField("Chart header", EditorStyles.boldLabel);
        bool anyExtra = false;
        foreach (UnityEngine.Object item in targets)
            anyExtra |= IsExtra(((AssetImporter)item).assetPath);
        for (int key = 0; key < Keys.Length; key++)
        {
            if (key == FirstTimingKey)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Timing", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox(
                    "Changing either value moves the timing of EVERY note in this chart. " +
                    "Check the result by ear in ChartMaker.", MessageType.Warning);
            }
            // extraName is only valid in Extra.rd.
            using (new EditorGUI.DisabledScope(Keys[key] == "extraName" && !anyExtra))
            {
                EditorGUI.showMixedValue = mixed[key] && !changed[key];
                EditorGUI.BeginChangeCheck();
                string value = EditorGUILayout.DelayedTextField(Labels[key], values[key] ?? string.Empty);
                if (EditorGUI.EndChangeCheck()) { values[key] = value; changed[key] = true; }
                EditorGUI.showMixedValue = false;
            }
        }
        EditorGUILayout.HelpBox(
            "Jacket File: a file name in the same folder, or empty for the song's jacket. " +
            "The level is set on the song's SongData asset. Notes are not changed here.",
            MessageType.None);
        if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, messageType);

        using (new EditorGUI.DisabledScope(Array.IndexOf(changed, true) < 0))
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Revert")) { message = null; Read(); }
            if (GUILayout.Button("Save to .rd")) Save();
        }
    }

    private void Save()
    {
        int saved = 0;
        try
        {
            foreach (UnityEngine.Object item in targets)
            {
                string assetPath = ((AssetImporter)item).assetPath;
                JObject chart = Load(assetPath);
                for (int key = 0; key < Keys.Length; key++)
                {
                    if (!changed[key]) continue;
                    if (Keys[key] == "extraName" && !IsExtra(assetPath)) continue;
                    if (key >= FirstTimingKey) chart[Keys[key]] = ParseNumber(key, values[key]);
                    else chart[Keys[key]] = Validate(Keys[key], values[key]);
                }
                chart["revision"] = Guid.NewGuid().ToString("N");
                // Save parses the whole chart again and keeps the previous file as .bak.
                ChartEffectFileStore.Save(Path.GetFullPath(assetPath),
                    chart.ToString(Formatting.Indented));
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                saved++;
            }
            message = "Saved " + saved + " chart file(s).";
            messageType = MessageType.Info;
        }
        catch (Exception exception)
        {
            message = "Save stopped after " + saved + " file(s): " + exception.Message;
            messageType = MessageType.Error;
        }
        Read();
    }

    private static string Validate(string key, string value)
    {
        value = (value ?? string.Empty).Trim();
        if (key == "musicId") SongContentCodec.ValidateId(value, "musicId");
        else if (key == "author" && value.Length == 0)
            throw new FormatException("Chart author is required.");
        else if (key == "extraName" && value.Length == 0)
            throw new FormatException("Extra.rd requires extraName.");
        else if (key == "jacketFile" && value.Length > 0)
            SongContentCodec.ValidateFileName(value, "jacketFile");
        return value;
    }

    private static decimal ParseNumber(int key, string text)
    {
        if (!decimal.TryParse((text ?? string.Empty).Trim(),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out decimal number))
            throw new FormatException(Labels[key] + " must be a number.");
        if (Keys[key] == "baseBpm" && number <= 0m)
            throw new FormatException("Base BPM must be greater than zero.");
        return number;
    }

    private static bool IsExtra(string assetPath) =>
        SongChartFiles.GetDifficultyIdFromFileName(Path.GetFileName(assetPath)) == "extra";

    private static JObject Load(string assetPath)
    {
        // Dates must stay plain strings, so the default date parsing is off.
        using var reader = new JsonTextReader(new StringReader(
            File.ReadAllText(Path.GetFullPath(assetPath))))
        {
            DateParseHandling = DateParseHandling.None,
            FloatParseHandling = FloatParseHandling.Decimal
        };
        return JObject.Load(reader);
    }
}
