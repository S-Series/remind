using System;
using REmind.Common.UI;
using REmind.Gameplay;
using REmind.Gameplay.Demo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Authors the song shop overlay prefab and places it in Bootstrap beside
/// the other overlays. Layout values are placeholders; edit the prefab
/// afterwards. Home gets a temporary SHOP button left of Settings.
/// </summary>
public static class ShopOverlayPrefabBuilder
{
    private const string PrefabPath = "Assets/Prefabs/UI/ShopOverlay.prefab";
    private static readonly Color Dim = new(0f, 0f, 0f, 0.82f);
    private static readonly Color PanelColor = new(0.055f, 0.075f, 0.14f, 0.96f);
    private static readonly Color ButtonColor = new(0.13f, 0.17f, 0.29f, 0.98f);
    private static readonly Color ButtonSelected = new(0.45f, 0.55f, 0.95f, 1f);
    private static TMP_FontAsset font;

    [MenuItem("ReMind/Build Shop Overlay")]
    public static void Build()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Art/Fonts/NanumMyeongjo SDF.asset") ??
            TMP_Settings.defaultFontAsset;
        BuildPrefab();
        BindBootstrap();
        BindHome();
        AssetDatabase.SaveAssets();
        Debug.Log("SHOP_OVERLAY_BUILT");
    }

    private static void BuildPrefab()
    {
        GameObject root = new("ShopOverlay", typeof(RectTransform), typeof(Image),
            typeof(ShopOverlayController));
        try
        {
            Stretch((RectTransform)root.transform);
            root.GetComponent<Image>().color = Dim;

            var list = new GameObject("List", typeof(RectTransform),
                typeof(NavigationScope));
            list.transform.SetParent(root.transform, false);
            Stretch((RectTransform)list.transform);
            Label(list.transform, "Heading", "SHOP", 56f,
                new Vector2(-560f, 440f), new Vector2(640f, 80f),
                TextAlignmentOptions.Left);
            TMP_Text balance = Label(list.transform, "Balance", string.Empty, 32f,
                new Vector2(520f, 440f), new Vector2(680f, 60f),
                TextAlignmentOptions.Right);
            var rows = new GameObject("Rows", typeof(RectTransform));
            rows.transform.SetParent(list.transform, false);
            var rowsRect = (RectTransform)rows.transform;
            rowsRect.anchoredPosition = new Vector2(-560f, 340f);
            rowsRect.sizeDelta = new Vector2(640f, 0f);
            Button rowTemplate = MakeButton(rows.transform, "Row Template", "곡",
                Vector2.zero, new Vector2(640f, 56f), 0, 0);
            rowTemplate.gameObject.SetActive(false);
            TMP_Text empty = Label(list.transform, "Empty", "지금 살 수 있는 곡이 없습니다.",
                30f, new Vector2(-560f, 300f), new Vector2(640f, 60f),
                TextAlignmentOptions.Left);
            Button close = MakeButton(list.transform, "Close", "닫기",
                new Vector2(-760f, -450f), new Vector2(240f, 64f), 0, 0);

            RectTransform detail = Box(list.transform, "Detail", PanelColor);
            detail.anchoredPosition = new Vector2(420f, 0f);
            detail.sizeDelta = new Vector2(880f, 760f);
            TMP_Text title = Label(detail, "Title", string.Empty, 42f,
                new Vector2(0f, 290f), new Vector2(800f, 80f), TextAlignmentOptions.Left);
            TMP_Text artist = Label(detail, "Artist", string.Empty, 26f,
                new Vector2(0f, 220f), new Vector2(800f, 50f), TextAlignmentOptions.Left);
            TMP_Text price = Label(detail, "Price", string.Empty, 34f,
                new Vector2(0f, 120f), new Vector2(800f, 60f), TextAlignmentOptions.Left);
            TMP_Text status = Label(detail, "Status", string.Empty, 28f,
                new Vector2(0f, 20f), new Vector2(800f, 100f),
                TextAlignmentOptions.TopLeft);

            // Confirm, drawn over the list. Cancel is the default.
            RectTransform confirm = Box(root.transform, "Confirm", Dim);
            Stretch(confirm);
            confirm.gameObject.AddComponent<NavigationScope>();
            RectTransform panel = Box(confirm, "Panel", PanelColor);
            panel.sizeDelta = new Vector2(900f, 320f);
            TMP_Text message = Label(panel, "Message", string.Empty, 32f,
                new Vector2(0f, 60f), new Vector2(820f, 140f), TextAlignmentOptions.Center);
            Button cancel = MakeButton(panel, "Cancel", "취소",
                new Vector2(-150f, -90f), new Vector2(240f, 72f), 0, 0);
            Button buy = MakeButton(panel, "Buy", "구매",
                new Vector2(150f, -90f), new Vector2(240f, 72f), 0, 1);
            NavigationScope confirmScope = confirm.GetComponent<NavigationScope>();
            NavigationNode cancelNode = cancel.GetComponent<NavigationNode>();
            confirmScope.SetNodes(new[] { cancelNode, buy.GetComponent<NavigationNode>() },
                cancelNode);
            NavigationScope listScope = list.GetComponent<NavigationScope>();
            NavigationNode closeNode = close.GetComponent<NavigationNode>();
            listScope.SetNodes(new[] { closeNode }, closeNode);
            confirm.gameObject.SetActive(false);

            var data = new SerializedObject(root.GetComponent<ShopOverlayController>());
            Assign(data, "listScope", listScope);
            Assign(data, "rowContainer", rowsRect);
            Assign(data, "rowTemplate", rowTemplate);
            Assign(data, "closeButton", close);
            Assign(data, "balanceLabel", balance);
            Assign(data, "detailTitle", title);
            Assign(data, "detailArtist", artist);
            Assign(data, "detailPrice", price);
            Assign(data, "detailStatus", status);
            Assign(data, "emptyLabel", empty.gameObject);
            Assign(data, "confirmPanel", confirm.gameObject);
            Assign(data, "confirmScope", confirmScope);
            Assign(data, "confirmMessage", message);
            Assign(data, "confirmCancel", cancel);
            Assign(data, "confirmBuy", buy);
            data.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void BindBootstrap()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity");
        AppRoot app = null;
        foreach (GameObject sceneRoot in scene.GetRootGameObjects())
            if (!app) app = sceneRoot.GetComponentInChildren<AppRoot>(true);
        if (!app) throw new InvalidOperationException("AppRoot is missing in Bootstrap.");
        var serialized = new SerializedObject(app);
        var settings = serialized.FindProperty("settingsPopup")
            .objectReferenceValue as Component;
        if (!settings)
            throw new InvalidOperationException("AppRoot has no settings popup to sit beside.");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Transform parent = settings.transform.parent;
        Transform existing = parent.Find(prefab.name);
        GameObject instance = existing ? existing.gameObject
            : (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        var catalog = AssetDatabase.LoadAssetAtPath<MusicCatalog>(
            "Assets/Data/Music/MusicCatalog.asset");
        if (!catalog) throw new InvalidOperationException("MusicCatalog.asset is missing.");
        serialized.FindProperty("shopOverlay").objectReferenceValue =
            instance.GetComponent<ShopOverlayController>();
        serialized.FindProperty("shopCatalog").objectReferenceValue = catalog;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save " + scene.path);
    }

    /// <summary>Adds the temporary Home button once; an existing one is left as it is.</summary>
    public static void BindHome()
    {
        font = font ? font : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Art/Fonts/NanumMyeongjo SDF.asset") ?? TMP_Settings.defaultFontAsset;
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Home.unity");
        HomeMenuActions actions = null;
        Button settings = null;
        NavigationScope scope = null;
        foreach (GameObject sceneRoot in scene.GetRootGameObjects())
        {
            if (!actions) actions = sceneRoot.GetComponentInChildren<HomeMenuActions>(true);
            foreach (Button button in sceneRoot.GetComponentsInChildren<Button>(true))
            {
                if (button.name == "SHOP_Button") return;
                if (button.name == "Settings_Button") settings = button;
            }
        }
        NavigationNode settingsNode = settings
            ? settings.GetComponent<NavigationNode>() : null;
        if (!actions || !settingsNode)
            throw new InvalidOperationException("Home has no actions or Settings button.");
        foreach (GameObject sceneRoot in scene.GetRootGameObjects())
            foreach (NavigationScope candidate in
                     sceneRoot.GetComponentsInChildren<NavigationScope>(true))
            {
                SerializedProperty list = new SerializedObject(candidate).FindProperty("nodes");
                for (int index = 0; index < list.arraySize; index++)
                    if (list.GetArrayElementAtIndex(index).objectReferenceValue == settingsNode)
                        scope = candidate;
            }
        if (!scope) throw new InvalidOperationException("Home Settings is in no navigation scope.");

        // Temporary spot: Settings' rect, one button to the left, same row.
        RectTransform from = (RectTransform)settings.transform;
        RectTransform rect = Box(from.parent, "SHOP_Button", ButtonColor);
        rect.gameObject.layer = settings.gameObject.layer;
        rect.anchorMin = from.anchorMin;
        rect.anchorMax = from.anchorMax;
        rect.pivot = from.pivot;
        rect.sizeDelta = new Vector2(Mathf.Max(from.rect.width, 120f), from.rect.height);
        rect.anchoredPosition = from.anchoredPosition -
            new Vector2(from.rect.width * 0.5f + rect.sizeDelta.x * 0.5f + 16f, 0f);
        var shop = rect.gameObject.AddComponent<Button>();
        ColorBlock colors = shop.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = colors.selectedColor = ButtonSelected;
        shop.colors = colors;
        TMP_Text label = Label(rect, "Label", "SHOP", 24f, Vector2.zero, Vector2.zero,
            TextAlignmentOptions.Center);
        Stretch(label.rectTransform);
        label.gameObject.layer = rect.gameObject.layer;
        UnityEditor.Events.UnityEventTools.AddPersistentListener(shop.onClick,
            actions.OpenShop);

        var node = rect.gameObject.AddComponent<NavigationNode>();
        var nodeData = new SerializedObject(node);
        nodeData.FindProperty("selectable").objectReferenceValue = shop;
        nodeData.FindProperty("row").intValue = settingsNode.Row;
        nodeData.FindProperty("column").intValue = settingsNode.Column - 1;
        nodeData.FindProperty("selectionGraphics").arraySize = 0;
        nodeData.ApplyModifiedPropertiesWithoutUndo();
        var scopeData = new SerializedObject(scope);
        SerializedProperty nodes = scopeData.FindProperty("nodes");
        nodes.arraySize++;
        nodes.GetArrayElementAtIndex(nodes.arraySize - 1).objectReferenceValue = node;
        scopeData.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save " + scene.path);
        Debug.Log("HOME_SHOP_BUTTON_ADDED");
    }

    private static Button MakeButton(Transform parent, string objectName,
        string caption, Vector2 position, Vector2 size, int row, int column)
    {
        RectTransform rect = Box(parent, objectName, ButtonColor);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var button = rect.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = colors.selectedColor = ButtonSelected;
        button.colors = colors;
        Label(rect, "Label", caption, 28f, Vector2.zero, size - new Vector2(32f, 0f),
            TextAlignmentOptions.Center);
        var node = rect.gameObject.AddComponent<NavigationNode>();
        var data = new SerializedObject(node);
        data.FindProperty("selectable").objectReferenceValue = button;
        data.FindProperty("row").intValue = row;
        data.FindProperty("column").intValue = column;
        data.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    private static void Assign(SerializedObject data, string field,
        UnityEngine.Object value)
    {
        SerializedProperty property = data.FindProperty(field);
        if (property == null)
            throw new InvalidOperationException("Unknown shop field: " + field);
        property.objectReferenceValue = value;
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
