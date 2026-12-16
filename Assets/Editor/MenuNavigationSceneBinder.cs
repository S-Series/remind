using System;
using System.Collections.Generic;
using System.Reflection;
using REmind.Common.UI;
using REmind.Gameplay.Demo;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Puts the Music Select and Result screens on the shared menu navigation
/// without rebuilding authored UI. Safe to run again.
/// </summary>
public static class MenuNavigationSceneBinder
{
    private const string MusicSelectPath = "Assets/Scenes/MusicSelect.unity";
    private const string ResultPath = "Assets/Scenes/Result.unity";
    private const string SearchFieldName = "Search Field";
    private const string CourseButtonName = "Course Button";
    private const string CourseLibraryPath = "Assets/Data/Courses/CourseLibrary.asset";

    [MenuItem("REmind/Bind Menu Navigation (Music Select, Result)")]
    public static void Bind()
    {
        InScene(MusicSelectPath, BindMusicSelect);
        InScene(ResultPath, scene =>
        {
            ResultMenuActions actions = Find<ResultMenuActions>(scene);
            if (!actions)
                throw new InvalidOperationException("Result menu actions are missing.");
            BindResultActions(scene, actions);
        });
        Debug.Log("Menu navigation bound for Music Select and Result.");
    }

    /// <summary>Also called by the Result builders, which save the scene themselves.</summary>
    public static void BindResultActions(Scene scene, ResultMenuActions actions)
    {
        Transform root = actions.transform;
        var nodes = new List<NavigationNode>();
        NavigationNode initial = null;
        string[] names = { "RETRY_Button", "NEXT_Button", "MUSIC_SELECT_Button" };
        for (int column = 0; column < names.Length; column++)
        {
            Button button = root.Find(names[column])?.GetComponent<Button>();
            if (!button)
                throw new InvalidOperationException("Missing Result button: " + names[column]);
            // A disabled button (NEXT) is skipped by the grid lookup at runtime.
            NavigationNode node = Node(button, 1, column);
            nodes.Add(node);
            if (column == names.Length - 1) initial = node;
        }
        var actionData = new SerializedObject(actions);
        actionData.FindProperty("retryButton").objectReferenceValue =
            root.Find(names[0]).GetComponent<Button>();
        actionData.FindProperty("nextButton").objectReferenceValue =
            root.Find(names[1]).GetComponent<Button>();
        actionData.ApplyModifiedPropertiesWithoutUndo();
        // Optional row above MUSIC SELECT; hidden unless the result opened a story.
        Button story = root.Find("NEW_STORY_Button")?.GetComponent<Button>();
        if (story) nodes.Add(Node(story, 0, names.Length - 1));
        MenuNavigationController controller = Controller(actions.gameObject, scene);
        NavigationScope scope = Scope(actions.gameObject, controller, nodes, initial,
            actions.MusicSelect);
        SetInitialScope(controller, scope);
    }

    private static void BindMusicSelect(Scene scene)
    {
        MusicSelectController select = Find<MusicSelectController>(scene);
        if (!select)
            throw new InvalidOperationException("MusicSelectController is missing.");
        var selectData = new SerializedObject(select);
        MenuNavigationController controller = Controller(select.gameObject, scene);

        Button play = FindButton(scene, "PlaySelectedSong");
        if (!play) throw new InvalidOperationException("Music Select has no Play button.");
        NavigationNode playNode = Node(play, 0, 0);
        NavigationScope selectScope = Scope(select.gameObject, controller,
            new List<NavigationNode> { playNode }, playNode, select.Back);
        SetInitialScope(controller, selectScope);

        SerializedProperty categories = selectData.FindProperty("categoryButtons");
        if (categories.arraySize == 0)
            throw new InvalidOperationException("Music Select has no category buttons.");
        var categoryNodes = new List<NavigationNode>();
        Transform categoryRoot = null;
        for (int row = 0; row < categories.arraySize; row++)
        {
            var button = (Button)categories.GetArrayElementAtIndex(row).objectReferenceValue;
            if (!button)
                throw new InvalidOperationException("Category button " + row + " is missing.");
            categoryNodes.Add(Node(button, row, 0));
            categoryRoot = button.transform.parent;
        }
        NavigationScope categoryScope = Scope(categoryRoot.gameObject, controller,
            categoryNodes, categoryNodes[0], null);

        TMP_InputField search = SearchField(scene, selectData);
        NavigationNode searchNode = Node(search, 0, 0);
        NavigationScope searchScope = Scope(search.gameObject, controller,
            new List<NavigationNode> { searchNode }, searchNode, null);

        selectData.FindProperty("navigation").objectReferenceValue = controller;
        selectData.FindProperty("selectScope").objectReferenceValue = selectScope;
        selectData.FindProperty("categoryScope").objectReferenceValue = categoryScope;
        selectData.FindProperty("searchScope").objectReferenceValue = searchScope;
        selectData.FindProperty("searchField").objectReferenceValue = search;
        var courses = AssetDatabase.LoadAssetAtPath<REmind.Gameplay.CourseLibrary>(CourseLibraryPath);
        if (!courses)
            throw new InvalidOperationException("Course library is missing: " + CourseLibraryPath);
        selectData.FindProperty("courseLibrary").objectReferenceValue = courses;
        selectData.ApplyModifiedPropertiesWithoutUndo();
        CourseButton(select, search);

        var notice = (GameNoticePopupController)selectData
            .FindProperty("noticePopup").objectReferenceValue;
        if (notice)
        {
            var noticeData = new SerializedObject(notice);
            if (noticeData.FindProperty("scope").objectReferenceValue)
            {
                noticeData.FindProperty("navigation").objectReferenceValue = controller;
                noticeData.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    // Temporary placement under the sort and filter label until the layout is decided.
    private static TMP_InputField SearchField(Scene scene, SerializedObject selectData)
    {
        var label = (TMP_Text)selectData.FindProperty("sortFilterLabel").objectReferenceValue;
        if (!label)
            throw new InvalidOperationException("Music Select has no sort and filter label.");
        Transform parent = label.transform.parent;
        Transform existing = parent.Find(SearchFieldName);
        TMP_InputField field = existing ? existing.GetComponent<TMP_InputField>() : null;
        if (!field)
        {
            GameObject created = TMP_DefaultControls.CreateInputField(
                new TMP_DefaultControls.Resources());
            created.name = SearchFieldName;
            created.layer = label.gameObject.layer;
            foreach (Transform child in created.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = label.gameObject.layer;
            created.transform.SetParent(parent, false);
            field = created.GetComponent<TMP_InputField>();
            var rect = (RectTransform)created.transform;
            var labelRect = (RectTransform)label.transform;
            rect.anchorMin = labelRect.anchorMin;
            rect.anchorMax = labelRect.anchorMax;
            rect.pivot = labelRect.pivot;
            rect.sizeDelta = new Vector2(labelRect.sizeDelta.x, 40f);
            rect.anchoredPosition = labelRect.anchoredPosition +
                Vector2.down * (labelRect.sizeDelta.y + 8f);
            created.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.17f, 0.78f);
            foreach (TMP_Text text in created.GetComponentsInChildren<TMP_Text>(true))
            {
                text.font = label.font;
                text.fontSize = label.fontSize;
                text.color = text == field.placeholder
                    ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
            }
            if (field.placeholder is TMP_Text placeholder)
                placeholder.text = "곡 검색  (Tab)";
        }
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.restoreOriginalTextOnEscape = false;
        field.text = string.Empty;
        EditorUtility.SetDirty(field);
        return field;
    }

    // Temporary mouse-only entry under the search field until a course screen exists.
    private static void CourseButton(MusicSelectController select, TMP_InputField search)
    {
        Transform parent = search.transform.parent;
        if (parent.Find(CourseButtonName)) return;
        GameObject created = TMP_DefaultControls.CreateButton(
            new TMP_DefaultControls.Resources());
        created.name = CourseButtonName;
        foreach (Transform child in created.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = search.gameObject.layer;
        created.transform.SetParent(parent, false);
        var rect = (RectTransform)created.transform;
        var searchRect = (RectTransform)search.transform;
        rect.anchorMin = searchRect.anchorMin;
        rect.anchorMax = searchRect.anchorMax;
        rect.pivot = searchRect.pivot;
        rect.sizeDelta = searchRect.sizeDelta;
        rect.anchoredPosition = searchRect.anchoredPosition +
            Vector2.down * (searchRect.sizeDelta.y + 8f);
        created.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.17f, 0.78f);
        TMP_Text label = created.GetComponentInChildren<TMP_Text>(true);
        label.font = search.textComponent.font;
        label.fontSize = search.textComponent.fontSize;
        label.color = Color.white;
        label.text = "연속 도전 (임시)";
        UnityEventTools.AddPersistentListener(
            created.GetComponent<Button>().onClick, select.StartFirstCourse);
    }

    private static NavigationNode Node(Selectable selectable, int row, int column)
    {
        NavigationNode node = selectable.GetComponent<NavigationNode>();
        bool added = !node;
        if (added) node = selectable.gameObject.AddComponent<NavigationNode>();
        var data = new SerializedObject(node);
        data.FindProperty("selectable").objectReferenceValue = selectable;
        data.FindProperty("row").intValue = row;
        data.FindProperty("column").intValue = column;
        if (added) data.FindProperty("selectionGraphics").arraySize = 0;
        data.ApplyModifiedPropertiesWithoutUndo();
        return node;
    }

    private static NavigationScope Scope(GameObject owner,
        MenuNavigationController controller, List<NavigationNode> nodes,
        NavigationNode initial, UnityAction cancel)
    {
        NavigationScope scope = owner.GetComponent<NavigationScope>();
        if (!scope) scope = owner.AddComponent<NavigationScope>();
        var data = new SerializedObject(scope);
        data.FindProperty("controller").objectReferenceValue = controller;
        data.FindProperty("initialSelection").objectReferenceValue = initial;
        SerializedProperty list = data.FindProperty("nodes");
        list.arraySize = nodes.Count;
        for (int index = 0; index < nodes.Count; index++)
            list.GetArrayElementAtIndex(index).objectReferenceValue = nodes[index];
        data.ApplyModifiedPropertiesWithoutUndo();

        var onCancel = (UnityEvent)typeof(NavigationScope)
            .GetField("onCancel", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(scope);
        for (int index = onCancel.GetPersistentEventCount() - 1; index >= 0; index--)
            UnityEventTools.RemovePersistentListener(onCancel, index);
        if (cancel != null) UnityEventTools.AddPersistentListener(onCancel, cancel);
        EditorUtility.SetDirty(scope);
        return scope;
    }

    private static MenuNavigationController Controller(GameObject owner, Scene scene)
    {
        // Not a scene-wide search: popups carry a controller of their own.
        MenuNavigationController controller =
            owner.GetComponent<MenuNavigationController>();
        if (!controller) controller = owner.AddComponent<MenuNavigationController>();
        var data = new SerializedObject(controller);
        data.FindProperty("eventSystem").objectReferenceValue = Find<EventSystem>(scene);
        data.ApplyModifiedPropertiesWithoutUndo();
        return controller;
    }

    private static void SetInitialScope(MenuNavigationController controller,
        NavigationScope scope)
    {
        var data = new SerializedObject(controller);
        data.FindProperty("initialScope").objectReferenceValue = scope;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Button FindButton(Scene scene, string method)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
                for (int index = 0; index < button.onClick.GetPersistentEventCount(); index++)
                    if (button.onClick.GetPersistentMethodName(index) == method)
                        return button;
        return null;
    }

    private static T Find<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found) return found;
        }
        return null;
    }

    private static void InScene(string path, Action<Scene> bind)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            bind(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new InvalidOperationException("Could not save " + path);
        }
        finally
        {
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
