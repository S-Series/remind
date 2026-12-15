using System;
using REmind.Gameplay.Demo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Assigns Result presenter references without rebuilding authored UI.</summary>
public static class ResultSceneDataBinder
{
    private const string ScenePath = "Assets/Scenes/Result.unity";

    [MenuItem("REmind/Bind Result Scene Data")]
    public static void Bind()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            Transform layout = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Canvas canvas = root.GetComponentInChildren<Canvas>(true);
                if (!canvas) continue;
                layout = canvas.transform.Find("ResultLayout");
                if (!layout && canvas.transform.Find("02_SongInformation"))
                    layout = canvas.transform;
                if (layout) break;
            }
            if (!layout) throw new InvalidOperationException("ResultLayout was not found.");
            ResultScenePresenter presenter = layout.GetComponent<ResultScenePresenter>() ??
                layout.gameObject.AddComponent<ResultScenePresenter>();
            var serialized = new SerializedObject(presenter);
            var catalog = AssetDatabase.LoadAssetAtPath<MusicCatalog>(
                "Assets/Data/Music/MusicCatalog.asset");
            if (!catalog) throw new InvalidOperationException("MusicCatalog is missing.");
            serialized.FindProperty("catalog").objectReferenceValue = catalog;

            Set<TMP_Text>(serialized, layout, "songTitle", "02_SongInformation/Music Title");
            Set<TMP_Text>(serialized, layout, "songArtist", "02_SongInformation/Music Artist");
            Set<TMP_Text>(serialized, layout, "jacketIllustrator", "02_SongInformation/Jacket illustrater");
            Set<Image>(serialized, layout, "jacket", "02_SongInformation/Jacket/Temp_Jacket_1x1_SpriteSlot");
            Set<TMP_Text>(serialized, layout, "difficultyLevel", "02_SongInformation/Difficulty/Jacket illustrater");
            serialized.FindProperty("difficultyLabels").arraySize = 0;
            serialized.FindProperty("judgementPercents").arraySize = 0;
            Set<TMP_Text>(serialized, layout, "scoreValue", "03_Score/Score_Value");
            Set<TMP_Text>(serialized, layout, "clearTypeValue", "03_Score/Idle_Label");
            Set<Image>(serialized, layout, "rankImage", "04_Rank/Rank Icon");
            SerializedProperty sprites = serialized.FindProperty("rankSprites");
            string[] grades = { "d", "c", "b", "a", "s" };
            sprites.arraySize = grades.Length;
            for (int index = 0; index < grades.Length; index++)
            {
                string path = "Assets/Art/UI/Rank/rank_" + grades[index] + "_glyph_200.png";
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!sprite) throw new InvalidOperationException("Missing rank sprite: " + path);
                sprites.GetArrayElementAtIndex(index).objectReferenceValue = sprite;
            }
            SetArray<TMP_Text>(serialized, layout, "judgementCounts", new[]
            {
                "05_Judgements/Perfect+/Count", "05_Judgements/Perfect/Count",
                "05_Judgements/Great/Count", "05_Judgements/Lost/Count"
            });
            Set<TMP_Text>(serialized, layout, "comboValue", "03_Score/MaxCombo");
            Set<TMP_Text>(serialized, layout, "accuracyValue", "03_Score/Accuracy_Value");
            Set<Button>(serialized, layout, "retryButton", "11_Actions/RETRY_Button");
            Set<GameObject>(serialized, layout, "newRecordLabel", "03_Score/New Record");
            Set<GameObject>(serialized, layout, "memorySection", "07_Memory");
            Set<TMP_Text>(serialized, layout, "memoryTitle", "07_Memory/Memory_Title");
            Set<TMP_Text>(serialized, layout, "memorySubtitle", "07_Memory/Memory_Subtitle");
            Set<TMP_Text>(serialized, layout, "memoryQuote", "07_Memory/Memory_Quote");
            // These displays were removed; stale reward references now point at Player UI.
            foreach (string field in new[] { "selectedDifficulty", "rankValue", "rankCaption",
                "accuracyFill", "newRecordUnderline", "rewardSection", "rewardLabel",
                "fragmentCount", "fragmentName", "otherReward", "rightQuoteSection", "songMemo", "songQuote" })
                serialized.FindProperty(field).objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Transform actionsRoot = layout.Find("11_Actions");
            ResultMenuActions actions = actionsRoot.GetComponent<ResultMenuActions>();
            if (!actions) throw new InvalidOperationException("Result menu actions are missing.");
            BindAction(actionsRoot, "RETRY_Button", actions, actions.Retry);
            BindAction(actionsRoot, "NEXT_Button", actions, actions.Next);
            BindAction(actionsRoot, "MUSIC_SELECT_Button", actions, actions.MusicSelect);
            MenuNavigationSceneBinder.BindResultActions(scene, actions);
            EditorUtility.SetDirty(actions);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save Result scene.");
            Debug.Log("Result scene data references bound.");
        }
        finally
        {
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static Button BindAction(Transform root, string path, ResultMenuActions actions,
        UnityAction callback)
    {
        Button button = root.Find(path)?.GetComponent<Button>();
        if (!button) throw new InvalidOperationException("Missing Result button: " + path);
        int count = 0;
        bool correct = false;
        for (int index = 0; index < button.onClick.GetPersistentEventCount(); index++)
            if (button.onClick.GetPersistentTarget(index) is ResultMenuActions)
            {
                count++;
                correct = button.onClick.GetPersistentTarget(index) == actions &&
                    button.onClick.GetPersistentMethodName(index) == callback.Method.Name &&
                    button.onClick.GetPersistentListenerState(index) == UnityEventCallState.RuntimeOnly;
            }
        if (count == 1 && correct) return button;
        for (int index = button.onClick.GetPersistentEventCount() - 1; index >= 0; index--)
            if (button.onClick.GetPersistentTarget(index) is ResultMenuActions)
                UnityEventTools.RemovePersistentListener(button.onClick, index);
        UnityEventTools.AddPersistentListener(button.onClick, callback);
        EditorUtility.SetDirty(button);
        return button;
    }

    private static void Set<T>(SerializedObject owner, Transform layout, string field,
        string path) where T : UnityEngine.Object
    {
        Transform found = layout.Find(path);
        if (!found) throw new InvalidOperationException("Missing Result UI: " + path);
        T value = typeof(T) == typeof(GameObject)
            ? found.gameObject as T : found.GetComponent(typeof(T)) as T;
        if (!value) throw new InvalidOperationException("Missing component at " + path);
        owner.FindProperty(field).objectReferenceValue = value;
    }

    private static void SetArray<T>(SerializedObject owner, Transform layout,
        string field, string[] paths) where T : UnityEngine.Object
    {
        SerializedProperty array = owner.FindProperty(field);
        array.arraySize = paths.Length;
        for (int index = 0; index < paths.Length; index++)
        {
            Transform found = layout.Find(paths[index]);
            T value = found ? found.GetComponent(typeof(T)) as T : null;
            if (!value) throw new InvalidOperationException("Missing Result UI: " + paths[index]);
            array.GetArrayElementAtIndex(index).objectReferenceValue = value;
        }
    }
}
