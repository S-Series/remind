using System;
using REmind.Charting;
using REmind.Common.UI;
using REmind.Gameplay;
using REmind.Gameplay.Demo;
using REmind.Gameplay.Story;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Authors the story overlay prefab, a sample story catalog (only when none
/// exists), places the overlay in Bootstrap and adds the "new story" button
/// to Result. Layout values are placeholders; edit the prefab afterwards.
/// </summary>
public static class StoryOverlayPrefabBuilder
{
    private const string PrefabPath = "Assets/Prefabs/UI/StoryOverlay.prefab";
    private const string CatalogPath = "Assets/Data/Story/StoryCatalog.asset";
    private static readonly Color Dim = new(0f, 0f, 0f, 0.82f);
    private static readonly Color PanelColor = new(0.055f, 0.075f, 0.14f, 0.96f);
    private static readonly Color ButtonColor = new(0.13f, 0.17f, 0.29f, 0.98f);
    private static readonly Color ButtonSelected = new(0.45f, 0.55f, 0.95f, 1f);
    private static TMP_FontAsset font;

    [MenuItem("ReMind/Build Story Overlay")]
    public static void Build()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Art/Fonts/NanumMyeongjo SDF.asset") ??
            TMP_Settings.defaultFontAsset;
        StoryCatalog catalog = EnsureCatalog();
        BuildPrefab();
        BindBootstrap(catalog);
        BindResult();
        AssetDatabase.SaveAssets();
        Debug.Log("STORY_OVERLAY_BUILT");
    }

    // Placeholder entries that exercise every list state. Not story content.
    private static StoryCatalog EnsureCatalog()
    {
        var existing = AssetDatabase.LoadAssetAtPath<StoryCatalog>(CatalogPath);
        if (existing) return existing;
        if (!AssetDatabase.IsValidFolder("Assets/Data/Story"))
            AssetDatabase.CreateFolder("Assets/Data", "Story");
        var catalog = ScriptableObject.CreateInstance<StoryCatalog>();
        var data = new SerializedObject(catalog);
        SerializedProperty entries = data.FindProperty("entries");
        AddEntry(entries, "sample-open", "(샘플) 처음부터 열린 이야기",
            SongHiddenType.NotHidden, string.Empty, string.Empty, null);
        AddEntry(entries, "sample-clear-i", "(샘플) 곡을 클리어하면 열리는 이야기",
            SongHiddenType.NotHidden, "곡 'i'를 아무 난이도로 클리어", string.Empty, "i");
        AddEntry(entries, "sample-masked", "(샘플) 가려진 이야기",
            SongHiddenType.Masked, string.Empty, string.Empty, "designant");
        AddEntry(entries, "sample-puzzle", "(샘플) 힌트만 보이는 이야기",
            SongHiddenType.Puzzle, string.Empty, "(샘플 힌트) 비가 그친 뒤에.",
            "lament_rain");
        AddEntry(entries, "sample-invisible", "(샘플) 열리기 전에는 목록에 없는 이야기",
            SongHiddenType.Invisible, string.Empty, string.Empty, "super_ambulance");
        data.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(catalog, CatalogPath);
        return catalog;
    }

    private static void AddEntry(SerializedProperty entries, string id, string title,
        SongHiddenType hidden, string condition, string hint, string clearedMusicId)
    {
        entries.arraySize++;
        SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
        entry.FindPropertyRelative("id").stringValue = id;
        entry.FindPropertyRelative("title").stringValue = title;
        entry.FindPropertyRelative("characters").stringValue = "(샘플) 등장인물";
        entry.FindPropertyRelative("hiddenType").intValue = (int)hidden;
        entry.FindPropertyRelative("conditionText").stringValue = condition;
        entry.FindPropertyRelative("hint").stringValue = hint;
        entry.FindPropertyRelative("ruleMode").intValue = (int)StoryRuleMode.All;
        SerializedProperty rules = entry.FindPropertyRelative("rules");
        rules.arraySize = clearedMusicId == null ? 0 : 1;
        if (clearedMusicId != null)
        {
            SerializedProperty rule = rules.GetArrayElementAtIndex(0);
            rule.FindPropertyRelative("kind").intValue = (int)StoryRuleKind.SongCleared;
            rule.FindPropertyRelative("musicId").stringValue = clearedMusicId;
            rule.FindPropertyRelative("minimumDifficultyId").stringValue = string.Empty;
        }
        SerializedProperty paragraphs = entry.FindPropertyRelative("paragraphs");
        paragraphs.arraySize = 2;
        paragraphs.GetArrayElementAtIndex(0).stringValue =
            "(샘플 본문 1쪽) 화면 확인용 임시 글입니다. 실제 이야기가 아닙니다.";
        paragraphs.GetArrayElementAtIndex(1).stringValue =
            "(샘플 본문 2쪽) 마지막 쪽에서 '읽기 완료'를 누르면 읽음으로 저장됩니다.";
    }

    private static void BuildPrefab()
    {
        GameObject root = new("StoryOverlay", typeof(RectTransform), typeof(Image),
            typeof(StoryOverlayController));
        try
        {
            Stretch((RectTransform)root.transform);
            root.GetComponent<Image>().color = Dim;

            // List
            var list = new GameObject("List", typeof(RectTransform),
                typeof(NavigationScope));
            list.transform.SetParent(root.transform, false);
            Stretch((RectTransform)list.transform);
            Label(list.transform, "Heading", "STORY", 56f,
                new Vector2(-560f, 440f), new Vector2(640f, 80f),
                TextAlignmentOptions.Left);
            var rows = new GameObject("Rows", typeof(RectTransform));
            rows.transform.SetParent(list.transform, false);
            var rowsRect = (RectTransform)rows.transform;
            rowsRect.anchoredPosition = new Vector2(-560f, 340f);
            rowsRect.sizeDelta = new Vector2(640f, 0f);
            Button rowTemplate = MakeButton(rows.transform, "Row Template", "제목",
                Vector2.zero, new Vector2(640f, 56f), 28f);
            rowTemplate.gameObject.SetActive(false);
            TMP_Text empty = Label(list.transform, "Empty", "아직 이야기가 없습니다.", 30f,
                new Vector2(-560f, 300f), new Vector2(640f, 60f),
                TextAlignmentOptions.Left);
            Button close = MakeButton(list.transform, "Close", "닫기",
                new Vector2(-760f, -450f), new Vector2(240f, 64f), 28f);

            RectTransform detail = Box(list.transform, "Detail", PanelColor);
            detail.anchoredPosition = new Vector2(420f, 0f);
            detail.sizeDelta = new Vector2(880f, 760f);
            TMP_Text detailTitle = Label(detail, "Title", string.Empty, 42f,
                new Vector2(0f, 290f), new Vector2(800f, 80f), TextAlignmentOptions.Left);
            TMP_Text detailCharacters = Label(detail, "Characters", string.Empty, 26f,
                new Vector2(0f, 220f), new Vector2(800f, 50f), TextAlignmentOptions.Left);
            TMP_Text detailBody = Label(detail, "Body", string.Empty, 28f,
                new Vector2(0f, 60f), new Vector2(800f, 240f),
                TextAlignmentOptions.TopLeft);

            // Reader, drawn over the list
            RectTransform reader = Box(root.transform, "Reader", PanelColor);
            Stretch(reader);
            reader.gameObject.AddComponent<NavigationScope>();
            TMP_Text readerTitle = Label(reader, "Title", string.Empty, 46f,
                new Vector2(0f, 420f), new Vector2(1400f, 80f), TextAlignmentOptions.Center);
            TMP_Text readerBody = Label(reader, "Body", string.Empty, 34f,
                new Vector2(0f, 40f), new Vector2(1300f, 600f),
                TextAlignmentOptions.TopLeft);
            TMP_Text readerPage = Label(reader, "Page", string.Empty, 26f,
                new Vector2(0f, -360f), new Vector2(300f, 40f), TextAlignmentOptions.Center);
            TMP_Text readerError = Label(reader, "Error", string.Empty, 26f,
                new Vector2(0f, -400f), new Vector2(1200f, 40f), TextAlignmentOptions.Center);
            readerError.color = new Color(1f, 0.45f, 0.45f, 1f);
            Button previous = MakeButton(reader, "Previous", "이전",
                new Vector2(-180f, -460f), new Vector2(280f, 68f), 28f);
            Button next = MakeButton(reader, "Next", "다음",
                new Vector2(180f, -460f), new Vector2(280f, 68f), 28f);
            NavigationNode previousNode = previous.GetComponent<NavigationNode>();
            NavigationNode nextNode = next.GetComponent<NavigationNode>();
            previousNode.SetGridPosition(0, 0);
            nextNode.SetGridPosition(0, 1);
            NavigationScope readerScope = reader.GetComponent<NavigationScope>();
            readerScope.SetNodes(new[] { previousNode, nextNode }, nextNode);
            NavigationScope listScope = list.GetComponent<NavigationScope>();
            NavigationNode closeNode = close.GetComponent<NavigationNode>();
            listScope.SetNodes(new[] { closeNode }, closeNode);
            reader.gameObject.SetActive(false);

            var data = new SerializedObject(root.GetComponent<StoryOverlayController>());
            Assign(data, "listScope", listScope);
            Assign(data, "rowContainer", rowsRect);
            Assign(data, "rowTemplate", rowTemplate);
            Assign(data, "closeButton", close);
            Assign(data, "detailTitle", detailTitle);
            Assign(data, "detailCharacters", detailCharacters);
            Assign(data, "detailBody", detailBody);
            Assign(data, "emptyLabel", empty.gameObject);
            Assign(data, "readerPanel", reader.gameObject);
            Assign(data, "readerScope", readerScope);
            Assign(data, "readerTitle", readerTitle);
            Assign(data, "readerBody", readerBody);
            Assign(data, "readerPage", readerPage);
            Assign(data, "readerError", readerError);
            Assign(data, "previousButton", previous);
            Assign(data, "nextButton", next);
            Assign(data, "nextLabel", next.GetComponentInChildren<TMP_Text>(true));
            data.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void BindBootstrap(StoryCatalog catalog)
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity");
        AppRoot app = Find<AppRoot>(scene);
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
        serialized.FindProperty("storyOverlay").objectReferenceValue =
            instance.GetComponent<StoryOverlayController>();
        serialized.FindProperty("storyCatalog").objectReferenceValue = catalog;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Save(scene);
    }

    private static void BindResult()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Result.unity");
        ResultMenuActions actions = Find<ResultMenuActions>(scene);
        ResultScenePresenter presenter = Find<ResultScenePresenter>(scene);
        Transform anchor = actions.transform.Find("MUSIC_SELECT_Button");
        if (!anchor)
            throw new InvalidOperationException("Result has no MUSIC_SELECT_Button.");
        Transform existing = actions.transform.Find("NEW_STORY_Button");
        Button button = existing ? existing.GetComponent<Button>() : null;
        if (!button)
        {
            // Temporary spot: same rect as MUSIC SELECT, one row above it.
            RectTransform from = (RectTransform)anchor;
            RectTransform rect = Box(actions.transform, "NEW_STORY_Button", ButtonColor);
            rect.gameObject.layer = anchor.gameObject.layer;
            rect.anchorMin = from.anchorMin;
            rect.anchorMax = from.anchorMax;
            rect.pivot = from.pivot;
            rect.sizeDelta = from.sizeDelta;
            rect.anchoredPosition = from.anchoredPosition +
                new Vector2(0f, from.rect.height + 16f);
            button = rect.gameObject.AddComponent<Button>();
            SetColors(button);
            TMP_Text label = Label(rect, "Label", "새 이야기", 26f, Vector2.zero,
                Vector2.zero, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            label.gameObject.layer = rect.gameObject.layer;
            UnityEventTools.AddPersistentListener(button.onClick, actions.OpenNewStory);
            rect.gameObject.SetActive(false);
        }
        var serialized = new SerializedObject(presenter);
        serialized.FindProperty("newStoryButton").objectReferenceValue = button;
        serialized.FindProperty("newStoryLabel").objectReferenceValue =
            button.GetComponentInChildren<TMP_Text>(true);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        MenuNavigationSceneBinder.BindResultActions(scene, actions);
        Save(scene);
    }

    private static Button MakeButton(Transform parent, string objectName,
        string caption, Vector2 position, Vector2 size, float fontSize)
    {
        RectTransform rect = Box(parent, objectName, ButtonColor);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var button = rect.gameObject.AddComponent<Button>();
        SetColors(button);
        Label(rect, "Label", caption, fontSize, Vector2.zero, size - new Vector2(32f, 0f),
            TextAlignmentOptions.Center);
        var node = rect.gameObject.AddComponent<NavigationNode>();
        var data = new SerializedObject(node);
        data.FindProperty("selectable").objectReferenceValue = button;
        data.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    private static void SetColors(Button button)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = colors.selectedColor = ButtonSelected;
        button.colors = colors;
    }

    private static void Assign(SerializedObject data, string field,
        UnityEngine.Object value)
    {
        SerializedProperty property = data.FindProperty(field);
        if (property == null)
            throw new InvalidOperationException("Unknown overlay field: " + field);
        property.objectReferenceValue = value;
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
