using System;
using System.Collections.Generic;
using System.Reflection;
using REmind.Common.UI;
using REmind.Gameplay;
using REmind.Gameplay.Demo;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Authors the shared settings popup and wires its three entry points:
/// Bootstrap AppRoot (Home), the Game pause menu, and Music Select.
/// Rows are not authored here; the popup generates them from GameSettingsItems.
/// </summary>
public static class SettingsPopupPrefabBuilder
{
    private const string PrefabPath = "Assets/Prefabs/UI/SettingsPopup.prefab";
    private const string BootstrapScene = "Assets/Scenes/Bootstrap.unity";
    private const string GameScene = "Assets/Scenes/Game.unity";
    private const string MusicSelectScene = "Assets/Scenes/MusicSelect.unity";
    private const string LegacyOverlayName = "SettingsOverlay";
    private static readonly Color PanelColor = new(0.055f, 0.075f, 0.14f, 0.96f);
    private static readonly Color InnerColor = new(0.075f, 0.10f, 0.18f, 0.91f);
    private static readonly Color ButtonColor = new(0.13f, 0.17f, 0.29f, 0.98f);
    private static readonly Color RowColor = new(0.10f, 0.13f, 0.23f, 0.95f);
    private static readonly Color RowSelected = new(0.24f, 0.31f, 0.55f, 1f);
    private static readonly Color Accent = new(0.65f, 0.70f, 0.98f, 1f);
    private static TMP_FontAsset font;

    [MenuItem("ReMind/Build Settings Popup")]
    public static void Build()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Art/Fonts/NanumMyeongjo SDF.asset") ??
            TMP_Settings.defaultFontAsset;
        BuildPrefab();
        BindBootstrap();
        BindGamePause();
        BindMusicSelect();
        AssetDatabase.SaveAssets();
        Debug.Log("SETTINGS_POPUP_BUILT");
    }

    private static void BuildPrefab()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI"))
            AssetDatabase.CreateFolder("Assets/Prefabs", "UI");

        GameObject root = new("SettingsPopup", typeof(RectTransform),
            typeof(Image), typeof(CanvasGroup), typeof(NavigationScope),
            typeof(MenuNavigationController), typeof(SettingsPopupController));
        RectTransform rootRect = (RectTransform)root.transform;
        Stretch(rootRect);
        Image blocker = root.GetComponent<Image>();
        blocker.color = new Color(0.005f, 0.012f, 0.035f, 0.78f);
        blocker.raycastTarget = true;
        CanvasGroup group = root.GetComponent<CanvasGroup>();
        NavigationScope scope = root.GetComponent<NavigationScope>();
        SettingsPopupController controller =
            root.GetComponent<SettingsPopupController>();

        RectTransform panel = Box(rootRect, "SettingsPanel", Vector2.zero,
            new Vector2(1200, 860), PanelColor);
        AddOutline(panel.gameObject, Accent, new Vector2(2, -2));
        Label(panel, "Heading", "SETTINGS  ·  설정", 44,
            new Vector2(-300, 375), new Vector2(560, 60),
            TextAlignmentOptions.Left);
        Label(panel, "Hint", "Q / E  분류      ← / →  값 변경      ESC  닫기", 17,
            new Vector2(300, 375), new Vector2(540, 36),
            TextAlignmentOptions.Right).color = Accent;
        Box(panel, "HeaderRule", new Vector2(0, 338), new Vector2(1120, 2), Accent);

        RectTransform tabs = Box(panel, "Tabs", new Vector2(0, 295),
            new Vector2(1120, 56), new Color(0, 0, 0, 0));
        HorizontalLayoutGroup tabLayout = tabs.gameObject
            .AddComponent<HorizontalLayoutGroup>();
        tabLayout.spacing = 12;
        tabLayout.childAlignment = TextAnchor.MiddleLeft;
        tabLayout.childControlWidth = tabLayout.childControlHeight = false;
        tabLayout.childForceExpandWidth = tabLayout.childForceExpandHeight = false;
        Button tabTemplate = ButtonAt(tabs, "TabTemplate", "분류",
            Vector2.zero, new Vector2(220, 50), 22);
        tabTemplate.gameObject.SetActive(false);

        ScrollRect scroll = BuildList(panel, out RectTransform content,
            out SettingsRowView rowTemplate);

        TMP_Text description = Label(panel, "Description", string.Empty, 19,
            new Vector2(0, -322), new Vector2(1100, 44),
            TextAlignmentOptions.Left);
        description.color = Accent;
        TMP_Text status = Label(panel, "SaveStatus", "변경 사항은 즉시 저장됩니다.",
            18, new Vector2(-180, -380), new Vector2(720, 36),
            TextAlignmentOptions.Left);
        Button close = ButtonAt(panel, "Close", "CLOSE  ·  닫기",
            new Vector2(450, -380), new Vector2(240, 48), 19);

        SerializedObject scopeData = new(scope);
        scopeData.FindProperty("canvasGroup").objectReferenceValue = group;
        scopeData.FindProperty("initialSelection").objectReferenceValue =
            close.GetComponent<NavigationNode>();
        SerializedProperty nodeList = scopeData.FindProperty("nodes");
        nodeList.arraySize = 1;
        nodeList.GetArrayElementAtIndex(0).objectReferenceValue =
            close.GetComponent<NavigationNode>();
        scopeData.ApplyModifiedPropertiesWithoutUndo();
        UnityEvent onCancel = (UnityEvent)typeof(NavigationScope)
            .GetField("onCancel", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(scope);
        UnityEventTools.AddPersistentListener(onCancel, controller.RequestClose);
        UnityEventTools.AddPersistentListener(close.onClick, controller.RequestClose);

        SerializedObject data = new(controller);
        data.FindProperty("scope").objectReferenceValue = scope;
        data.FindProperty("ownNavigation").objectReferenceValue =
            root.GetComponent<MenuNavigationController>();
        data.FindProperty("tabContainer").objectReferenceValue = tabs;
        data.FindProperty("tabTemplate").objectReferenceValue = tabTemplate;
        data.FindProperty("rowContainer").objectReferenceValue = content;
        data.FindProperty("rowTemplate").objectReferenceValue = rowTemplate;
        data.FindProperty("scroll").objectReferenceValue = scroll;
        data.FindProperty("description").objectReferenceValue = description;
        data.FindProperty("status").objectReferenceValue = status;
        data.FindProperty("closeButton").objectReferenceValue = close;
        data.ApplyModifiedPropertiesWithoutUndo();
        OverlayPresentationPrefabBinder.Configure(root, panel, controller);

        root.SetActive(false);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static ScrollRect BuildList(RectTransform panel,
        out RectTransform content, out SettingsRowView rowTemplate)
    {
        RectTransform list = Box(panel, "List", new Vector2(0, -15),
            new Vector2(1120, 560), InnerColor);
        ScrollRect scroll = list.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;

        RectTransform viewport = Box(list, "Viewport", Vector2.zero,
            Vector2.zero, new Color(0, 0, 0, 0));
        Stretch(viewport);
        viewport.offsetMin = new Vector2(10, 10);
        viewport.offsetMax = new Vector2(-10, -10);
        viewport.gameObject.AddComponent<RectMask2D>();
        viewport.GetComponent<Image>().raycastTarget = true;

        GameObject contentObject = new("Content", typeof(RectTransform),
            typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentObject.transform.SetParent(viewport, false);
        content = (RectTransform)contentObject.transform;
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.offsetMin = content.offsetMax = Vector2.zero;
        VerticalLayoutGroup layout = contentObject.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 6;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        contentObject.GetComponent<ContentSizeFitter>().verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport;
        scroll.content = content;

        GameObject row = new("RowTemplate", typeof(RectTransform), typeof(Image),
            typeof(SettingsRowView), typeof(NavigationNode), typeof(LayoutElement));
        row.transform.SetParent(content, false);
        row.GetComponent<LayoutElement>().preferredHeight = 56;
        Image background = row.GetComponent<Image>();
        background.color = RowColor;
        rowTemplate = row.GetComponent<SettingsRowView>();
        rowTemplate.transition = Selectable.Transition.None;
        rowTemplate.targetGraphic = background;

        TMP_Text label = Label(row.transform, "Label", "설정", 22,
            new Vector2(330, 0), new Vector2(600, 44), TextAlignmentOptions.Left);
        Anchor((RectTransform)label.transform, new Vector2(0, 0.5f));
        Button decrease = ButtonAt(row.transform, "Decrease", "<",
            new Vector2(-340, 0), new Vector2(54, 44), 24, false);
        Anchor((RectTransform)decrease.transform, new Vector2(1, 0.5f));
        TMP_Text value = Label(row.transform, "Value", "-", 22,
            new Vector2(-215, 0), new Vector2(190, 44), TextAlignmentOptions.Center);
        Anchor((RectTransform)value.transform, new Vector2(1, 0.5f));
        Button increase = ButtonAt(row.transform, "Increase", ">",
            new Vector2(-90, 0), new Vector2(54, 44), 24, false);
        Anchor((RectTransform)increase.transform, new Vector2(1, 0.5f));

        SerializedObject rowData = new(rowTemplate);
        rowData.FindProperty("label").objectReferenceValue = label;
        rowData.FindProperty("value").objectReferenceValue = value;
        rowData.FindProperty("decrease").objectReferenceValue = decrease;
        rowData.FindProperty("increase").objectReferenceValue = increase;
        rowData.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject nodeData = new(row.GetComponent<NavigationNode>());
        nodeData.FindProperty("selectable").objectReferenceValue = rowTemplate;
        SerializedProperty graphics = nodeData.FindProperty("selectionGraphics");
        graphics.arraySize = 1;
        graphics.GetArrayElementAtIndex(0).objectReferenceValue = background;
        nodeData.FindProperty("selectedColor").colorValue = RowSelected;
        nodeData.ApplyModifiedPropertiesWithoutUndo();
        row.SetActive(false);
        return scroll;
    }

    private static void BindBootstrap()
    {
        Scene scene = EditorSceneManager.OpenScene(BootstrapScene, OpenSceneMode.Single);
        AppRoot appRoot = null;
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.TryGetComponent(out appRoot)) break;
        if (!appRoot)
            throw new InvalidOperationException("Bootstrap AppRoot is missing.");
        if (!appRoot.GetComponent<Canvas>() || !appRoot.GetComponent<GraphicRaycaster>())
            throw new InvalidOperationException(
                "Bootstrap AppRoot has no overlay Canvas and GraphicRaycaster.");

        // The popup replaces the old hand-placed overlay; its items moved into GameSettingsItems.
        Transform legacy = appRoot.transform.Find(LegacyOverlayName);
        if (legacy) UnityEngine.Object.DestroyImmediate(legacy.gameObject);
        Transform existing = appRoot.transform.Find("SettingsPopup");
        if (existing) UnityEngine.Object.DestroyImmediate(existing.gameObject);

        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
        instance.transform.SetParent(appRoot.transform, false);
        Stretch((RectTransform)instance.transform);
        instance.transform.SetAsLastSibling();
        instance.SetActive(false);

        var data = new SerializedObject(appRoot);
        data.FindProperty("settingsPopup").objectReferenceValue =
            instance.GetComponent<SettingsPopupController>();
        data.ApplyModifiedPropertiesWithoutUndo();
        SaveScene(scene, BootstrapScene);
    }

    private static void BindGamePause()
    {
        Scene scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
        GameFlowController flow = FindInScene<GameFlowController>(scene);
        SerializedObject flowData = new(flow);
        NavigationScope pauseScope = (NavigationScope)flowData
            .FindProperty("pauseScope").objectReferenceValue;
        GameObject pausePanel = (GameObject)flowData
            .FindProperty("pausePanel").objectReferenceValue;
        if (!pauseScope || !pausePanel)
            throw new InvalidOperationException("Game pause menu is not wired.");

        Transform restart = pausePanel.transform.Find("RestartButton");
        Transform songSelect = pausePanel.transform.Find("PauseSongSelectButton");
        if (!restart || !songSelect)
            throw new InvalidOperationException("Pause buttons were not found.");
        Transform old = pausePanel.transform.Find("PauseSettingsButton");
        if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);

        GameObject settingsButton = UnityEngine.Object.Instantiate(
            songSelect.gameObject, pausePanel.transform, false);
        settingsButton.name = "PauseSettingsButton";
        RectTransform rect = (RectTransform)settingsButton.transform;
        RectTransform songRect = (RectTransform)songSelect;
        rect.anchoredPosition = songRect.anchoredPosition +
            (songRect.anchoredPosition - ((RectTransform)restart).anchoredPosition);
        TMP_Text caption = settingsButton.GetComponentInChildren<TMP_Text>(true);
        if (caption)
        {
            caption.gameObject.name = "PauseSettingsButtonLabel";
            caption.text = "Settings";
        }
        Button button = settingsButton.GetComponent<Button>();
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        UnityEventTools.AddPersistentListener(button.onClick, flow.OpenSettings);

        NavigationNode songNode = songSelect.GetComponent<NavigationNode>();
        NavigationNode node = settingsButton.GetComponent<NavigationNode>();
        SerializedObject nodeData = new(node);
        nodeData.FindProperty("selectable").objectReferenceValue = button;
        nodeData.FindProperty("row").intValue = songNode.Row + 1;
        nodeData.FindProperty("column").intValue = songNode.Column;
        nodeData.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject scopeData = new(pauseScope);
        SerializedProperty nodes = scopeData.FindProperty("nodes");
        for (int i = nodes.arraySize - 1; i >= 0; i--)
            if (!nodes.GetArrayElementAtIndex(i).objectReferenceValue)
                nodes.DeleteArrayElementAtIndex(i);
        nodes.arraySize++;
        nodes.GetArrayElementAtIndex(nodes.arraySize - 1)
            .objectReferenceValue = node;
        scopeData.ApplyModifiedPropertiesWithoutUndo();
        SaveScene(scene, GameScene);
    }

    private static void BindMusicSelect()
    {
        Scene scene = EditorSceneManager.OpenScene(MusicSelectScene, OpenSceneMode.Single);
        MusicSelectController musicSelect = FindInScene<MusicSelectController>(scene);
        Canvas canvas = null;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            Canvas candidate = go.GetComponentInChildren<Canvas>(true);
            if (!candidate) continue;
            if (!canvas || go.name == "Music Canvas") canvas = candidate;
            if (go.name == "Music Canvas") break;
        }
        if (!canvas)
            throw new InvalidOperationException("Music Select has no Canvas.");
        Transform old = canvas.transform.Find("Settings Button");
        if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);

        TMP_Text sceneText = canvas.GetComponentInChildren<TMP_Text>(true);
        TMP_FontAsset previousFont = font;
        if (sceneText && sceneText.font) font = sceneText.font;
        Button button = ButtonAt(canvas.transform, "Settings Button", "설정  (O)",
            new Vector2(-150, -50), new Vector2(220, 52), 22, false);
        font = previousFont;
        RectTransform rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 1);
        rect.anchoredPosition = new Vector2(-40, -40);
        UnityEventTools.AddPersistentListener(button.onClick, musicSelect.OpenSettings);
        SaveScene(scene, MusicSelectScene);
    }

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            T found = go.GetComponentInChildren<T>(true);
            if (found) return found;
        }
        throw new InvalidOperationException(typeof(T).Name + " was not found in " +
            scene.path);
    }

    private static void SaveScene(Scene scene, string path)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, path))
            throw new InvalidOperationException("Could not save " + path);
    }

    private static RectTransform Box(Transform parent, string name,
        Vector2 position, Vector2 size, Color color)
    {
        GameObject go = new(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)go.transform;
        Place(rect, position, size);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private static TMP_Text Label(Transform parent, string name,
        string caption, int size, Vector2 position, Vector2 dimensions,
        TextAlignmentOptions alignment)
    {
        GameObject go = new(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, position, dimensions);
        TMP_Text label = go.GetComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = caption;
        label.fontSize = size;
        label.color = new Color(0.93f, 0.94f, 1f);
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    private static Button ButtonAt(Transform parent, string name, string caption,
        Vector2 position, Vector2 size, int fontSize, bool navigable = true)
    {
        var components = new List<Type> { typeof(RectTransform), typeof(Image),
            typeof(Button) };
        if (navigable) components.Add(typeof(NavigationNode));
        GameObject go = new(name, components.ToArray());
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, position, size);
        Image background = go.GetComponent<Image>();
        background.color = ButtonColor;
        Button button = go.GetComponent<Button>();
        button.targetGraphic = background;
        Label(go.transform, "Label", caption, fontSize, Vector2.zero,
            size - new Vector2(12, 0), TextAlignmentOptions.Center);
        if (navigable)
        {
            SerializedObject data = new(go.GetComponent<NavigationNode>());
            data.FindProperty("selectable").objectReferenceValue = button;
            SerializedProperty graphics = data.FindProperty("selectionGraphics");
            graphics.arraySize = 1;
            graphics.GetArrayElementAtIndex(0).objectReferenceValue = background;
            data.FindProperty("selectedColor").colorValue = RowSelected;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        return button;
    }

    private static void AddOutline(GameObject go, Color color, Vector2 distance)
    {
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = distance;
    }

    private static void Anchor(RectTransform rect, Vector2 anchor) =>
        rect.anchorMin = rect.anchorMax = anchor;

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
