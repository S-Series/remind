using System;
using REmind.Common.UI;
using REmind.Gameplay;
using REmind.Gameplay.Demo;
using REmind.Gameplay.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Authors the exit confirmation and quick restart prefabs, places them in
/// Bootstrap and Game, and wires the rank letters and frames in Result and
/// Music Select. Layout values are placeholders; edit the prefabs afterwards.
/// Running it again keeps existing prefab instances and their scene overrides.
/// </summary>
public static class PlayUiPrefabBuilder
{
    private const string ExitPrefabPath = "Assets/Prefabs/UI/ExitConfirmPopup.prefab";
    private const string RestartPrefabPath = "Assets/Prefabs/UI/QuickRestartIndicator.prefab";
    private const string RankFolder = "Assets/Art/UI/Rank/";
    private static readonly Color Dim = new(0f, 0f, 0f, 0.6f);
    private static readonly Color PanelColor = new(0.055f, 0.075f, 0.14f, 0.96f);
    private static readonly Color ButtonColor = new(0.13f, 0.17f, 0.29f, 0.98f);
    private static readonly Color ButtonSelected = new(0.45f, 0.55f, 0.95f, 1f);
    private static TMP_FontAsset font;

    // Indexed by RankGrade. SS and SS+ have no art yet, so they stay empty.
    private static readonly string[] RankFileNames =
    {
        "d", "c", "b", "a", "s", "a_plus", "aa", "aa_plus", "s_plus", null, null
    };

    [MenuItem("ReMind/Build Play UI Prefabs")]
    public static void Build()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Art/Fonts/NanumMyeongjo SDF.asset") ??
            TMP_Settings.defaultFontAsset;
        BuildExitPrefab();
        BuildRestartPrefab();
        BindBootstrap();
        BindGame();
        BindRank("Assets/Scenes/Result.unity", typeof(ResultScenePresenter),
            "rankImage", "rankBorder");
        BindRank("Assets/Scenes/MusicSelect.unity", typeof(MusicSelectController),
            "selectedRank", "selectedRankBorder");
        AssetDatabase.SaveAssets();
        Debug.Log("PLAY_UI_PREFABS_BUILT");
    }

    /// <summary>Fills a Sprite[] indexed by RankGrade from Art/UI/Rank.</summary>
    public static void AssignRankSprites(SerializedObject owner, string field,
        string kind)
    {
        if (RankFileNames.Length != Enum.GetValues(typeof(RankGrade)).Length)
            throw new InvalidOperationException("Rank file table is out of date.");
        SerializedProperty sprites = owner.FindProperty(field);
        sprites.arraySize = RankFileNames.Length;
        for (int index = 0; index < RankFileNames.Length; index++)
        {
            Sprite sprite = null;
            if (RankFileNames[index] != null)
            {
                string path = RankFolder + "rank_" + RankFileNames[index] + "_" +
                    kind + "_200.png";
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!sprite)
                    throw new InvalidOperationException("Missing rank sprite: " + path);
            }
            sprites.GetArrayElementAtIndex(index).objectReferenceValue = sprite;
        }
    }

    private static void BuildExitPrefab()
    {
        GameObject root = new("ExitConfirmPopup", typeof(RectTransform),
            typeof(Image), typeof(NavigationScope), typeof(ExitConfirmPopup));
        try
        {
            Stretch((RectTransform)root.transform);
            root.GetComponent<Image>().color = Dim;

            RectTransform panel = Box(root.transform, "Panel", PanelColor);
            panel.sizeDelta = new Vector2(640f, 260f);
            Label(panel, "Message", "게임을 종료할까요?", 40f,
                new Vector2(0f, 50f), new Vector2(600f, 80f));
            NavigationNode cancel = ExitButton(panel, "Cancel", "취소", -150f, 0);
            NavigationNode quit = ExitButton(panel, "Quit", "종료", 150f, 1);

            NavigationScope scope = root.GetComponent<NavigationScope>();
            scope.SetNodes(new[] { cancel, quit }, cancel);
            var popup = new SerializedObject(root.GetComponent<ExitConfirmPopup>());
            popup.FindProperty("scope").objectReferenceValue = scope;
            popup.FindProperty("cancelButton").objectReferenceValue =
                cancel.GetComponent<Button>();
            popup.FindProperty("quitButton").objectReferenceValue =
                quit.GetComponent<Button>();
            popup.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, ExitPrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static NavigationNode ExitButton(Transform parent, string objectName,
        string caption, float x, int column)
    {
        RectTransform rect = Box(parent, objectName, ButtonColor);
        rect.anchoredPosition = new Vector2(x, -60f);
        rect.sizeDelta = new Vector2(240f, 72f);
        var button = rect.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = colors.selectedColor = ButtonSelected;
        button.colors = colors;
        Label(rect, "Label", caption, 30f, Vector2.zero, rect.sizeDelta);
        var node = rect.gameObject.AddComponent<NavigationNode>();
        node.SetGridPosition(0, column);
        return node;
    }

    private static void BuildRestartPrefab()
    {
        GameObject root = new("QuickRestartIndicator", typeof(RectTransform),
            typeof(QuickRestartIndicator));
        try
        {
            RectTransform rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 1f);
            rootRect.pivot = new Vector2(0.5f, 1f);
            rootRect.anchoredPosition = new Vector2(0f, -140f);
            rootRect.sizeDelta = new Vector2(360f, 60f);

            var visual = new GameObject("Visual", typeof(RectTransform));
            visual.transform.SetParent(root.transform, false);
            Stretch((RectTransform)visual.transform);
            Label(visual.transform, "Label", "RESTART", 26f,
                new Vector2(0f, 14f), new Vector2(360f, 32f));
            RectTransform track = Box(visual.transform, "Track", PanelColor);
            track.anchorMin = new Vector2(0f, 0f);
            track.anchorMax = new Vector2(1f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.anchoredPosition = Vector2.zero;
            track.sizeDelta = new Vector2(0f, 14f);
            RectTransform fill = Box(track, "Fill", ButtonSelected);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
            visual.SetActive(false);

            var indicator = new SerializedObject(
                root.GetComponent<QuickRestartIndicator>());
            indicator.FindProperty("visual").objectReferenceValue = visual;
            indicator.FindProperty("fill").objectReferenceValue = fill;
            indicator.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, RestartPrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void BindBootstrap()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity");
        AppRoot app = Find<AppRoot>(scene);
        var serialized = new SerializedObject(app);
        var settings = serialized.FindProperty("settingsPopup")
            .objectReferenceValue as Component;
        if (!settings)
            throw new InvalidOperationException("AppRoot has no settings popup to sit beside.");
        GameObject instance = PlaceInstance(ExitPrefabPath, settings.transform.parent);
        serialized.FindProperty("exitConfirm").objectReferenceValue =
            instance.GetComponent<ExitConfirmPopup>();
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Save(scene);
    }

    private static void BindGame()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        GameFlowController flow = Find<GameFlowController>(scene);
        var serialized = new SerializedObject(flow);
        var notice = serialized.FindProperty("startNotice")
            .objectReferenceValue as TMP_Text;
        Canvas canvas = notice ? notice.GetComponentInParent<Canvas>(true) : null;
        if (!canvas)
            throw new InvalidOperationException("Game has no flow canvas for the restart bar.");
        GameObject instance = PlaceInstance(RestartPrefabPath,
            canvas.rootCanvas.transform);
        serialized.FindProperty("quickRestartIndicator").objectReferenceValue =
            instance.GetComponent<QuickRestartIndicator>();
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Save(scene);
    }

    private static void BindRank(string scenePath, Type ownerType,
        string glyphField, string borderField)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath);
        UnityEngine.Object owner = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (owner == null) owner = root.GetComponentInChildren(ownerType, true);
        if (!owner)
            throw new InvalidOperationException(ownerType.Name + " is missing in " + scenePath);
        var serialized = new SerializedObject(owner);
        var glyph = serialized.FindProperty(glyphField).objectReferenceValue as Image;
        if (!glyph)
            throw new InvalidOperationException("Rank image is not assigned in " + scenePath);

        // The frame shares the letters' rect and is drawn just behind them.
        Transform existing = glyph.transform.parent.Find("Rank Border");
        Image border = existing ? existing.GetComponent<Image>() : null;
        if (!border)
        {
            var go = new GameObject("Rank Border", typeof(RectTransform), typeof(Image));
            go.layer = glyph.gameObject.layer;
            go.transform.SetParent(glyph.transform.parent, false);
            RectTransform from = glyph.rectTransform, to = (RectTransform)go.transform;
            to.anchorMin = from.anchorMin;
            to.anchorMax = from.anchorMax;
            to.pivot = from.pivot;
            to.anchoredPosition = from.anchoredPosition;
            to.sizeDelta = from.sizeDelta;
            to.localRotation = from.localRotation;
            to.localScale = from.localScale;
            to.SetSiblingIndex(from.GetSiblingIndex());
            border = go.GetComponent<Image>();
            border.raycastTarget = false;
            border.preserveAspect = glyph.preserveAspect;
            border.enabled = false;
        }
        serialized.FindProperty(borderField).objectReferenceValue = border;
        AssignRankSprites(serialized, "rankSprites", "glyph");
        AssignRankSprites(serialized, "rankBorderSprites", "border");
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Save(scene);
    }

    private static GameObject PlaceInstance(string prefabPath, Transform parent)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (!prefab) throw new InvalidOperationException("Missing prefab: " + prefabPath);
        Transform existing = parent.Find(prefab.name);
        if (existing) return existing.gameObject;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.SetAsLastSibling();
        return instance;
    }

    private static T Find<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found) return found;
        }
        throw new InvalidOperationException(typeof(T).Name + " is missing in " + scene.path);
    }

    private static void Save(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save " + scene.path);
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

    private static void Label(Transform parent, string objectName, string text,
        float size, Vector2 position, Vector2 area)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var label = go.AddComponent<TextMeshProUGUI>();
        if (font) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = area;
    }
}
