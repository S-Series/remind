using System;
using REmind.Common.UI;
using REmind.Gameplay.Demo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Authors the ReMind records prefab and places it over the gallery mock-up
/// in the ReMind scene. The mock-up is left in the scene untouched, only
/// covered. Layout values are placeholders; edit the prefab afterwards.
/// </summary>
public static class ReMindRecordsBuilder
{
    private const string PrefabPath = "Assets/Prefabs/UI/ReMindRecords.prefab";
    private const string ScenePath = "Assets/Scenes/ReMind.unity";
    private static readonly Color Backdrop = new(0.03f, 0.04f, 0.09f, 1f);
    private static readonly Color PanelColor = new(0.055f, 0.075f, 0.14f, 0.96f);
    private static readonly Color ButtonColor = new(0.13f, 0.17f, 0.29f, 0.98f);
    private static readonly Color ButtonSelected = new(0.45f, 0.55f, 0.95f, 1f);
    private static TMP_FontAsset font;

    [MenuItem("ReMind/Build ReMind Records")]
    public static void Build()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Art/Fonts/NanumMyeongjo SDF.asset") ??
            TMP_Settings.defaultFontAsset;
        BuildPrefab();
        BindScene();
        AssetDatabase.SaveAssets();
        Debug.Log("REMIND_RECORDS_BUILT");
    }

    private static void BuildPrefab()
    {
        GameObject root = new("ReMindRecords", typeof(RectTransform), typeof(Image),
            typeof(NavigationScope), typeof(ReMindRecordsController));
        try
        {
            Stretch((RectTransform)root.transform);
            root.GetComponent<Image>().color = Backdrop;
            Label(root.transform, "Heading", "ReMind", 56f,
                new Vector2(-640f, 450f), new Vector2(480f, 80f),
                TextAlignmentOptions.Left);

            // One row, left to right: three tabs, song stepping, home.
            string[] tabNames = { "개요", "곡별 기록", "수집" };
            var tabs = new Button[tabNames.Length];
            var panels = new GameObject[tabNames.Length];
            for (int index = 0; index < tabNames.Length; index++)
            {
                tabs[index] = MakeButton(root.transform, "Tab " + index, tabNames[index],
                    new Vector2(-720f + index * 260f, 350f), new Vector2(240f, 64f), index);
                RectTransform panel = Box(root.transform, "Panel " + index, PanelColor);
                panel.anchoredPosition = new Vector2(0f, -40f);
                panel.sizeDelta = new Vector2(1680f, 660f);
                panels[index] = panel.gameObject;
            }
            TMP_Text overview = Label(panels[0].transform, "Text", string.Empty, 40f,
                Vector2.zero, new Vector2(1500f, 520f), TextAlignmentOptions.TopLeft);
            overview.lineSpacing = 40f;
            TMP_Text songTitle = Label(panels[1].transform, "Song Title", string.Empty, 44f,
                new Vector2(0f, 260f), new Vector2(1500f, 70f), TextAlignmentOptions.Left);
            TMP_Text songRows = Label(panels[1].transform, "Rows", string.Empty, 32f,
                new Vector2(0f, 0f), new Vector2(1500f, 400f), TextAlignmentOptions.TopLeft);
            songRows.lineSpacing = 30f;
            Button previous = MakeButton(panels[1].transform, "Previous Song", "◀ 이전 곡",
                new Vector2(-180f, -270f), new Vector2(260f, 60f), 3);
            Button next = MakeButton(panels[1].transform, "Next Song", "다음 곡 ▶",
                new Vector2(180f, -270f), new Vector2(260f, 60f), 4);
            TMP_Text songPage = Label(panels[1].transform, "Page", string.Empty, 26f,
                new Vector2(620f, -270f), new Vector2(240f, 40f), TextAlignmentOptions.Right);
            TMP_Text collection = Label(panels[2].transform, "Text", string.Empty, 36f,
                Vector2.zero, new Vector2(1500f, 520f), TextAlignmentOptions.TopLeft);
            collection.lineSpacing = 30f;
            Button home = MakeButton(root.transform, "Home", "←  HOME",
                new Vector2(-720f, -450f), new Vector2(240f, 60f), 5);
            panels[1].SetActive(false);
            panels[2].SetActive(false);

            NavigationScope scope = root.GetComponent<NavigationScope>();
            var nodes = new NavigationNode[]
            {
                tabs[0].GetComponent<NavigationNode>(), tabs[1].GetComponent<NavigationNode>(),
                tabs[2].GetComponent<NavigationNode>(), previous.GetComponent<NavigationNode>(),
                next.GetComponent<NavigationNode>(), home.GetComponent<NavigationNode>()
            };
            scope.SetNodes(nodes, nodes[0]);

            var data = new SerializedObject(root.GetComponent<ReMindRecordsController>());
            data.FindProperty("scope").objectReferenceValue = scope;
            SetArray(data.FindProperty("tabButtons"), tabs);
            SetArray(data.FindProperty("tabPanels"), panels);
            data.FindProperty("overviewText").objectReferenceValue = overview;
            data.FindProperty("songTitle").objectReferenceValue = songTitle;
            data.FindProperty("songRows").objectReferenceValue = songRows;
            data.FindProperty("songPage").objectReferenceValue = songPage;
            data.FindProperty("previousSong").objectReferenceValue = previous;
            data.FindProperty("nextSong").objectReferenceValue = next;
            data.FindProperty("collectionText").objectReferenceValue = collection;
            data.FindProperty("homeButton").objectReferenceValue = home;
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void BindScene()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath);
        Canvas canvas = null;
        MenuNavigationController controller = null;
        foreach (GameObject sceneRoot in scene.GetRootGameObjects())
        {
            if (!canvas) canvas = sceneRoot.GetComponent<Canvas>();
            if (!controller) controller = sceneRoot.GetComponent<MenuNavigationController>();
        }
        if (!canvas || !controller)
            throw new InvalidOperationException("ReMind scene has no canvas or navigation.");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Transform existing = canvas.transform.Find(prefab.name);
        GameObject instance = existing ? existing.gameObject
            : (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
        instance.transform.SetAsLastSibling();

        var records = new SerializedObject(instance.GetComponent<ReMindRecordsController>());
        records.FindProperty("catalog").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<MusicCatalog>("Assets/Data/Music/MusicCatalog.asset");
        records.ApplyModifiedPropertiesWithoutUndo();
        NavigationScope scope = instance.GetComponent<NavigationScope>();
        var scopeData = new SerializedObject(scope);
        scopeData.FindProperty("controller").objectReferenceValue = controller;
        scopeData.ApplyModifiedPropertiesWithoutUndo();
        var controllerData = new SerializedObject(controller);
        controllerData.FindProperty("initialScope").objectReferenceValue = scope;
        controllerData.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save " + scene.path);
    }

    private static void SetArray(SerializedProperty array, UnityEngine.Object[] values)
    {
        array.arraySize = values.Length;
        for (int index = 0; index < values.Length; index++)
            array.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
    }

    private static Button MakeButton(Transform parent, string objectName,
        string caption, Vector2 position, Vector2 size, int column)
    {
        RectTransform rect = Box(parent, objectName, ButtonColor);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var button = rect.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = colors.selectedColor = ButtonSelected;
        button.colors = colors;
        Label(rect, "Label", caption, 28f, Vector2.zero, size, TextAlignmentOptions.Center);
        var node = rect.gameObject.AddComponent<NavigationNode>();
        var data = new SerializedObject(node);
        data.FindProperty("selectable").objectReferenceValue = button;
        data.FindProperty("row").intValue = 0;
        data.FindProperty("column").intValue = column;
        data.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static RectTransform Box(Transform parent, string objectName, Color color)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        return (RectTransform)go.transform;
    }

    private static TMP_Text Label(Transform parent, string objectName, string text,
        float size, Vector2 position, Vector2 area, TextAlignmentOptions alignment)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var label = go.AddComponent<TextMeshProUGUI>();
        if (font) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.alignment = alignment;
        label.raycastTarget = false;
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = area;
        return label;
    }
}
