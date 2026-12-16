using REmind.Gameplay.Demo;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One chart row on a SongData asset: the level is editable (two dropdowns or
/// free text); the values read from the .rd file are shown greyed out.
/// </summary>
[CustomPropertyDrawer(typeof(SongChartInfo))]
public sealed class SongChartInfoDrawer : PropertyDrawer
{
    internal static readonly string[] WholeLabels = BuildLabels(SongChartInfo.MaxLevelWhole, true);
    internal static readonly string[] DecimalLabels = BuildLabels(9, false);

    private static string[] BuildLabels(int max, bool undecided)
    {
        var labels = new string[max + 1];
        for (int value = 0; value <= max; value++) labels[value] = value.ToString();
        // 0 is kept so a chart whose level is not decided yet can say so.
        if (undecided) labels[0] = "-";
        return labels;
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
        EditorGUIUtility.singleLineHeight * 3 + EditorGUIUtility.standardVerticalSpacing * 2;

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        float line = EditorGUIUtility.singleLineHeight;
        float step = line + EditorGUIUtility.standardVerticalSpacing;
        var row = new Rect(position.x, position.y, position.width, line);
        string id = property.FindPropertyRelative("difficultyId").stringValue;
        string extraName = property.FindPropertyRelative("extraName").stringValue;
        EditorGUI.LabelField(row, string.IsNullOrEmpty(id) ? "(chart)" : id.ToUpperInvariant() +
            (string.IsNullOrEmpty(extraName) ? string.Empty : "  " + extraName),
            EditorStyles.boldLabel);

        row.y += step;
        SerializedProperty mode = property.FindPropertyRelative("levelMode");
        Rect field = EditorGUI.PrefixLabel(row, new GUIContent("Level"));
        float modeWidth = 80f, gap = 4f;
        EditorGUI.PropertyField(new Rect(field.x, field.y, modeWidth, line), mode, GUIContent.none);
        var rest = new Rect(field.x + modeWidth + gap, field.y,
            Mathf.Max(0f, field.width - modeWidth - gap), line);
        if (mode.hasMultipleDifferentValues) { }
        else if (mode.enumValueIndex == (int)SongLevelMode.Text)
            EditorGUI.PropertyField(rest, property.FindPropertyRelative("levelText"), GUIContent.none);
        else
        {
            float half = (rest.width - gap) * 0.5f;
            Popup(new Rect(rest.x, rest.y, half, line),
                property.FindPropertyRelative("levelWhole"), WholeLabels);
            Popup(new Rect(rest.x + half + gap, rest.y, half, line),
                property.FindPropertyRelative("levelDecimal"), DecimalLabels);
        }

        row.y += step;
        double bpmMin = property.FindPropertyRelative("bpmMin").doubleValue;
        double bpmMax = property.FindPropertyRelative("bpmMax").doubleValue;
        using (new EditorGUI.DisabledScope(true))
            EditorGUI.LabelField(row, "From .rd",
                "Author " + property.FindPropertyRelative("author").stringValue + "   BPM " +
                (bpmMin == bpmMax ? bpmMin.ToString("0.##") : bpmMin.ToString("0.##") + "-" + bpmMax.ToString("0.##")));
    }

    internal static void Popup(Rect rect, SerializedProperty value, string[] labels)
    {
        EditorGUI.showMixedValue = value.hasMultipleDifferentValues;
        EditorGUI.BeginChangeCheck();
        int picked = EditorGUI.Popup(rect, Mathf.Clamp(value.intValue, 0, labels.Length - 1), labels);
        if (EditorGUI.EndChangeCheck()) value.intValue = picked;
        EditorGUI.showMixedValue = false;
    }
}
