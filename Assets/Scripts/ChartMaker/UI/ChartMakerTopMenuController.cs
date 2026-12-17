using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public sealed partial class ChartMakerTopMenuController : MonoBehaviour
{
    private const string RuntimeThemeResourceName = "ChartMakerRuntimeTheme";

    [Header("UI")]
    [SerializeField] private VisualTreeAsset menuAsset;
    [SerializeField] private int sortingOrder = 100;

    [Header("File Commands")]
    [SerializeField] private ChartMakerInputRouter inputRouter;
    [SerializeField] private ChartToFile chartToFile;
    [SerializeField] private FileToChart fileToChart;
    [SerializeField] private ChartNoteSelectionController selectionController;
    [SerializeField] private ChartPlacementController placementController;
    [SerializeField] private GuideGenerate guideGenerate;
    [SerializeField] private ChartCore chartCore;
    [SerializeField] private ChartNoteEditPopupController noteEditPopup;
    [SerializeField] private ChartMakerManualTestPlay manualTestPlay;

    private UIDocument document;
    private PanelSettings runtimePanelSettings;
    private Button fileMenuButton;
    private Button editMenuButton;
    private Button viewMenuButton;
    private Button playbackMenuButton;
    private Button newChartButton;
    private Button openChartButton;
    private Button openMusicButton;
    private Button saveChartButton;
    private Button saveAsChartButton;
    private Button exportRuntimeButton;
    private Button exitButton;
    private Button undoButton;
    private Button redoButton;
    private Button deleteButton;
    private Button cancelButton;
    private Button showGuidesButton;
    private Button snapGuidesButton;
    private Button startTestPlayButton;
    private Button endTestPlayButton;
    private Button manualTestPlayButton;
    private Button audioDelayUpButton;
    private Button audioDelayDownButton;
    private Button audioDelayAutoButton;
    private Button savePendingButton;
    private Button discardPendingButton;
    private Button cancelPendingButton;
    private VisualElement menuDismissLayer;
    private VisualElement menuPopupHost;
    private VisualElement fileMenuPopup;
    private VisualElement editMenuPopup;
    private VisualElement viewMenuPopup;
    private VisualElement playbackMenuPopup;
    private VisualElement unsavedChangesOverlay;
    private Label unsavedChangesMessage;
    private VisualElement saveNoticeOverlay;
    private Label saveNoticeList;
    private Label documentStatusLabel;
    private PendingFileAction pendingFileAction;
    private TopMenuType openMenu;
    private bool isMenuBound;

    public VisualElement RootVisualElement => document?.rootVisualElement;
    public string CurrentStatusMessage => documentStatusLabel?.text;
    public event Action ChartOpened;

    /// <summary>미저장 변경 확인을 포함한 채보 파일 열기 흐름을 요청합니다.</summary>
    public void RequestOpenChartFile()
    {
        HandleOpenRequested();
    }

    /// <summary>음악 파일 선택 대화상자를 열고 선택한 음악을 로드합니다.</summary>
    public void RequestOpenMusicFile()
    {
        HandleOpenMusicRequested();
    }

    private void Awake()
    {
        if (!menuAsset)
        {
            Debug.LogError(
                "ChartMakerTopMenuController requires a menu UXML asset.",
                this);
            enabled = false;
            return;
        }

        runtimePanelSettings = ScriptableObject.CreateInstance<PanelSettings>();
        runtimePanelSettings.name = "ChartMaker Top Menu Panel Settings";
        runtimePanelSettings.hideFlags = HideFlags.DontSave;

        ThemeStyleSheet runtimeTheme =
            Resources.Load<ThemeStyleSheet>(RuntimeThemeResourceName);
        if (!runtimeTheme)
        {
            Debug.LogError(
                $"Could not load UI Toolkit theme '{RuntimeThemeResourceName}'.",
                this);
            enabled = false;
            return;
        }

        runtimePanelSettings.themeStyleSheet = runtimeTheme;

        document = GetComponent<UIDocument>();
        if (!document)
        {
            document = gameObject.AddComponent<UIDocument>();
        }

        document.panelSettings = runtimePanelSettings;
        document.visualTreeAsset = menuAsset;
        document.sortingOrder = sortingOrder;

        ResolveDependencies();
        ChartEditHistory.Clear();
        BindMenu();
    }

    private void OnEnable()
    {
        BindMenu();
    }

    private void OnDisable()
    {
        UnbindMenu();
    }

    private void OnDestroy()
    {
        UnbindMenu();

        if (runtimePanelSettings)
        {
            Destroy(runtimePanelSettings);
        }
    }

    private void ResolveDependencies()
    {
        // File and edit systems are Inspector references on this menu; it is the
        // owner that hands them to the components it drives.
        if (!noteEditPopup)
        {
            noteEditPopup = GetComponent<ChartNoteEditPopupController>();
        }

        if (chartToFile)
        {
            chartToFile.SetPlacementController(placementController);
        }
    }

    /// <summary>UXML의 상단 메뉴 항목을 편집 시스템의 실제 명령에 연결합니다.</summary>
    private void BindMenu()
    {
        if (isMenuBound || RootVisualElement == null)
        {
            return;
        }

        fileMenuButton = QueryButton("file-menu-button");
        editMenuButton = QueryButton("edit-menu-button");
        viewMenuButton = QueryButton("view-menu-button");
        playbackMenuButton = QueryButton("playback-menu-button");
        newChartButton = QueryButton("new-chart-menu-item");
        openChartButton = QueryButton("open-chart-menu-item");
        openMusicButton = QueryButton("open-music-menu-item");
        saveChartButton = QueryButton("save-chart-menu-item");
        saveAsChartButton = QueryButton("save-as-chart-menu-item");
        exportRuntimeButton = QueryButton("export-runtime-menu-item");
        exitButton = QueryButton("exit-chart-maker-menu-item");
        undoButton = QueryButton("undo-menu-item");
        redoButton = QueryButton("redo-menu-item");
        deleteButton = QueryButton("delete-menu-item");
        cancelButton = QueryButton("cancel-menu-item");
        showGuidesButton = QueryButton("show-guides-menu-item");
        snapGuidesButton = QueryButton("snap-guides-menu-item");
        startTestPlayButton = QueryButton("start-test-play-menu-item");
        endTestPlayButton = QueryButton("end-test-play-menu-item");
        manualTestPlayButton = QueryButton("manual-test-play-menu-item");
        audioDelayUpButton = QueryButton("audio-delay-up-menu-item");
        audioDelayDownButton = QueryButton("audio-delay-down-menu-item");
        audioDelayAutoButton = QueryButton("audio-delay-auto-menu-item");
        savePendingButton = QueryButton("save-pending-action-button");
        discardPendingButton = QueryButton("discard-pending-action-button");
        cancelPendingButton = QueryButton("cancel-pending-action-button");
        menuDismissLayer = RootVisualElement.Q<VisualElement>(
            "menu-dismiss-layer");
        menuPopupHost = RootVisualElement.Q<VisualElement>(
            "menu-popup-host");
        fileMenuPopup = RootVisualElement.Q<VisualElement>(
            "file-menu-popup");
        editMenuPopup = RootVisualElement.Q<VisualElement>(
            "edit-menu-popup");
        viewMenuPopup = RootVisualElement.Q<VisualElement>(
            "view-menu-popup");
        playbackMenuPopup = RootVisualElement.Q<VisualElement>(
            "playback-menu-popup");
        unsavedChangesOverlay = RootVisualElement.Q<VisualElement>(
            "unsaved-changes-overlay");
        unsavedChangesMessage = RootVisualElement.Q<Label>(
            "unsaved-changes-message");
        documentStatusLabel = RootVisualElement.Q<Label>(
            "document-status-label");

        if (!HasRequiredMenuElements())
        {
            Debug.LogError(
                "ChartMakerTopMenu UXML is missing one or more menu elements.",
                this);
            return;
        }

        fileMenuButton.clicked += ToggleFileMenu;
        editMenuButton.clicked += ToggleEditMenu;
        viewMenuButton.clicked += ToggleViewMenu;
        playbackMenuButton.clicked += TogglePlaybackMenu;
        newChartButton.clicked += HandleNewRequested;
        openChartButton.clicked += HandleOpenRequested;
        openMusicButton.clicked += HandleOpenMusicRequested;
        saveChartButton.clicked += HandleSaveRequested;
        saveAsChartButton.clicked += HandleSaveAsRequested;
        exportRuntimeButton.clicked += HandleExportRuntimeRequested;
        exitButton.clicked += HandleExitRequested;
        undoButton.clicked += HandleUndoRequested;
        redoButton.clicked += HandleRedoRequested;
        deleteButton.clicked += HandleDeleteRequested;
        cancelButton.clicked += HandleCancelRequested;
        showGuidesButton.clicked += HandleShowGuidesRequested;
        snapGuidesButton.clicked += HandleSnapGuidesRequested;
        startTestPlayButton.clicked += HandleStartTestPlayRequested;
        endTestPlayButton.clicked += HandleEndTestPlayRequested;
        manualTestPlayButton.clicked += HandleManualTestPlayRequested;
        audioDelayUpButton.clicked += HandleAudioDelayUpRequested;
        audioDelayDownButton.clicked += HandleAudioDelayDownRequested;
        audioDelayAutoButton.clicked += HandleAudioDelayAutoRequested;
        savePendingButton.clicked += HandleSavePendingAction;
        discardPendingButton.clicked += HandleDiscardPendingAction;
        cancelPendingButton.clicked += CancelPendingAction;
        menuDismissLayer.RegisterCallback<PointerDownEvent>(
            HandleMenuDismissed);

        if (inputRouter)
        {
            inputRouter.OpenChartRequested += HandleOpenRequested;
            inputRouter.OpenMusicRequested += HandleOpenMusicRequested;
            inputRouter.SaveRequested += HandleSaveRequested;
            inputRouter.UndoRequested += HandleUndoRequested;
            inputRouter.RedoRequested += HandleRedoRequested;
        }

        if (chartCore)
        {
            chartCore.TestPlaybackChanged += HandlePlaybackChanged;
            chartCore.TestPlaybackStartFailed +=
                HandleTestPlaybackStartFailed;
            chartCore.AudioClipChanged += HandleAudioClipChanged;
            chartCore.AudioLoadFailed += HandleAudioLoadFailed;
        }

        isMenuBound = true;
        AddCenterToolButton("Place Center Tap", () => placementController?.SelectCenterTap());
        AddCenterToolButton("Draw Knob Path", () => placementController?.SelectKnobPath());
        AddCenterToolButton("Insert Knob Point", () => placementController?.SelectInsertKnobPoint());
        AddCenterToolButton("Toggle Knob X Snap (0.25)", () => placementController?.ToggleKnobXSnap());
        AddCenterToolButton("Knob Segment: Linear", () => placementController?.SelectKnobLinear());
        AddCenterToolButton("Knob Segment: Sin", () => placementController?.SelectKnobSin());
        AddCenterToolButton("Knob Segment: Cos", () => placementController?.SelectKnobCos());
        AddCenterToolButton("Place Knob Start", () => placementController?.SelectKnobStart());
        AddCenterToolButton("Place Knob Middle", () => placementController?.SelectKnobMid());
        BindNoteGroupMenu();
        noteEditPopup?.Initialize(
            RootVisualElement,
            selectionController,
            placementController,
            fileToChart);
        if (inputRouter)
        {
            inputRouter.SetTextInputRoot(RootVisualElement);
        }
        HideMenus();
        HideUnsavedChangesDialog();
        SetEditingEnabled(!chartCore || !chartCore.IsTestPlaying);
        RefreshDocumentCommandState();
        RefreshEditMenuState();
        RefreshPlaybackMenuState();
    }

    private void AddCenterToolButton(string label, Action select)
    {
        string name = label.Replace(' ', '-');
        if (editMenuPopup.Q<Button>(name) != null) return;
        var button = new Button(() => { select(); HideMenus(); }) { name = name, text = label };
        button.AddToClassList("menu-item");
        editMenuPopup.Add(button);
    }

    private void UnbindMenu()
    {
        if (!isMenuBound)
        {
            return;
        }

        fileMenuButton.clicked -= ToggleFileMenu;
        editMenuButton.clicked -= ToggleEditMenu;
        viewMenuButton.clicked -= ToggleViewMenu;
        playbackMenuButton.clicked -= TogglePlaybackMenu;
        newChartButton.clicked -= HandleNewRequested;
        openChartButton.clicked -= HandleOpenRequested;
        openMusicButton.clicked -= HandleOpenMusicRequested;
        saveChartButton.clicked -= HandleSaveRequested;
        saveAsChartButton.clicked -= HandleSaveAsRequested;
        exportRuntimeButton.clicked -= HandleExportRuntimeRequested;
        exitButton.clicked -= HandleExitRequested;
        undoButton.clicked -= HandleUndoRequested;
        redoButton.clicked -= HandleRedoRequested;
        deleteButton.clicked -= HandleDeleteRequested;
        cancelButton.clicked -= HandleCancelRequested;
        showGuidesButton.clicked -= HandleShowGuidesRequested;
        snapGuidesButton.clicked -= HandleSnapGuidesRequested;
        startTestPlayButton.clicked -= HandleStartTestPlayRequested;
        endTestPlayButton.clicked -= HandleEndTestPlayRequested;
        manualTestPlayButton.clicked -= HandleManualTestPlayRequested;
        audioDelayUpButton.clicked -= HandleAudioDelayUpRequested;
        audioDelayDownButton.clicked -= HandleAudioDelayDownRequested;
        audioDelayAutoButton.clicked -= HandleAudioDelayAutoRequested;
        savePendingButton.clicked -= HandleSavePendingAction;
        discardPendingButton.clicked -= HandleDiscardPendingAction;
        cancelPendingButton.clicked -= CancelPendingAction;
        menuDismissLayer.UnregisterCallback<PointerDownEvent>(
            HandleMenuDismissed);

        if (inputRouter)
        {
            inputRouter.OpenChartRequested -= HandleOpenRequested;
            inputRouter.OpenMusicRequested -= HandleOpenMusicRequested;
            inputRouter.SaveRequested -= HandleSaveRequested;
            inputRouter.UndoRequested -= HandleUndoRequested;
            inputRouter.RedoRequested -= HandleRedoRequested;
        }

        if (chartCore)
        {
            chartCore.TestPlaybackChanged -= HandlePlaybackChanged;
            chartCore.TestPlaybackStartFailed -=
                HandleTestPlaybackStartFailed;
            chartCore.AudioClipChanged -= HandleAudioClipChanged;
            chartCore.AudioLoadFailed -= HandleAudioLoadFailed;
        }

        ChartExtraGroupState.Changed -= QueueNoteGroupMenuRebuild;
        isMenuBound = false;
    }

    private Button QueryButton(string elementName)
    {
        return RootVisualElement.Q<Button>(elementName);
    }

    private bool HasRequiredMenuElements()
    {
        return fileMenuButton != null &&
               editMenuButton != null &&
               viewMenuButton != null &&
               playbackMenuButton != null &&
               newChartButton != null &&
               openChartButton != null &&
               openMusicButton != null &&
               saveChartButton != null &&
               saveAsChartButton != null &&
               exportRuntimeButton != null &&
               exitButton != null &&
               undoButton != null &&
               redoButton != null &&
               deleteButton != null &&
               cancelButton != null &&
               showGuidesButton != null &&
               snapGuidesButton != null &&
               startTestPlayButton != null &&
               endTestPlayButton != null &&
               manualTestPlayButton != null &&
               audioDelayUpButton != null &&
               audioDelayDownButton != null &&
               audioDelayAutoButton != null &&
               savePendingButton != null &&
               discardPendingButton != null &&
               cancelPendingButton != null &&
               menuDismissLayer != null &&
               menuPopupHost != null &&
               fileMenuPopup != null &&
               editMenuPopup != null &&
               viewMenuPopup != null &&
               playbackMenuPopup != null &&
               unsavedChangesOverlay != null &&
               unsavedChangesMessage != null &&
               documentStatusLabel != null;
    }

    private void ToggleFileMenu()
    {
        RefreshDocumentCommandState();
        ToggleMenu(TopMenuType.File, fileMenuButton, fileMenuPopup);
    }

    private void ToggleEditMenu()
    {
        RefreshEditMenuState();
        ToggleMenu(TopMenuType.Edit, editMenuButton, editMenuPopup);
    }

    private void ToggleViewMenu()
    {
        RefreshViewMenuState();
        ToggleMenu(TopMenuType.View, viewMenuButton, viewMenuPopup);
    }

    private void TogglePlaybackMenu()
    {
        RefreshPlaybackMenuState();
        ToggleMenu(
            TopMenuType.Playback,
            playbackMenuButton,
            playbackMenuPopup);
    }

    private void ToggleMenu(
        TopMenuType menuType,
        Button sourceButton,
        VisualElement popup)
    {
        if (openMenu == menuType)
        {
            HideMenus();
            return;
        }

        HideAllPopups();
        openMenu = menuType;
        menuPopupHost.style.left = sourceButton.layout.x;
        menuPopupHost.style.display = DisplayStyle.Flex;
        menuDismissLayer.style.display = DisplayStyle.Flex;
        popup.style.display = DisplayStyle.Flex;
    }

    private void HideMenus()
    {
        openMenu = TopMenuType.None;
        HideAllPopups();
        menuDismissLayer.style.display = DisplayStyle.None;
        menuPopupHost.style.display = DisplayStyle.None;
    }

    private void HideAllPopups()
    {
        fileMenuPopup.style.display = DisplayStyle.None;
        editMenuPopup.style.display = DisplayStyle.None;
        viewMenuPopup.style.display = DisplayStyle.None;
        playbackMenuPopup.style.display = DisplayStyle.None;
    }

    private void HandleMenuDismissed(PointerDownEvent _)
    {
        HideMenus();
    }

    private void HandleUndoRequested()
    {
        HideMenus();

        if (!TryRequireDocumentEditing("undo"))
        {
            return;
        }

        if (placementController)
        {
            ChartEditHistory.Undo(placementController);
        }
    }

    private void HandleRedoRequested()
    {
        HideMenus();

        if (!TryRequireDocumentEditing("redo"))
        {
            return;
        }

        if (placementController)
        {
            ChartEditHistory.Redo(placementController);
        }
    }

    private void HandleDeleteRequested()
    {
        HideMenus();
        if (!TryRequireDocumentEditing("delete notes"))
        {
            return;
        }
        selectionController?.DeleteSelection();
    }

    private void HandleCancelRequested()
    {
        HideMenus();

        if (inputRouter)
        {
            inputRouter.CancelTool();
        }
        else
        {
            selectionController?.ClearSelection();
        }
    }

    private void HandleShowGuidesRequested()
    {
        guideGenerate?.ToggleGuidesVisible();
        RefreshViewMenuState();
    }

    private void HandleSnapGuidesRequested()
    {
        ChartPlacementController.UseYClamp =
            !ChartPlacementController.UseYClamp;
        RefreshViewMenuState();
    }

    private void HandleStartTestPlayRequested()
    {
        HideMenus();
        if (!chartCore)
        {
            SetStatus("In-Game Test Play is unavailable because ChartCore was not found.",
                true);
            return;
        }

        SetStatus("Preparing In-Game Test Play…", false);
        chartCore.StartTestPlay();
    }

    private void HandleEndTestPlayRequested()
    {
        HideMenus();
        chartCore?.EndTestPlay();
    }

    private void HandleManualTestPlayRequested()
    {
        HideMenus();
        if (!manualTestPlay)
        {
            SetStatus("Manual Test Play is unavailable in this scene.", true);
            return;
        }
        if (!manualTestPlay.TryStart(chartCore, out string error))
            SetStatus(error, true);
    }

    internal void HandleManualTestPlayReturned(string message, bool failed)
    {
        RefreshDocumentCommandState();
        RefreshEditMenuState();
        RefreshPlaybackMenuState();
        SetStatus(message, failed);
    }

    private void HandlePlaybackChanged(bool isPlaying)
    {
        HideMenus();
        // A previous listener can synchronously stop the session while every
        // subscriber is still receiving the original transition value. Drive
        // the editor lock from the committed core state, not a stale callback.
        bool actualPlaying = chartCore && chartCore.IsTestPlaying;
        if (actualPlaying)
        {
            CancelPendingAction();
        }
        SetEditingEnabled(!actualPlaying);
        RefreshDocumentCommandState();
        RefreshEditMenuState();
        RefreshPlaybackMenuState();
        SetStatus(actualPlaying ? "In-Game Test Play started. Editing is locked."
            : "In-Game Test Play stopped. Editing is available.", false);
    }

    private void HandleTestPlaybackStartFailed(string message)
    {
        // A rejected re-entrant/already-running start must not unlock the
        // document while the existing Preview session is still active.
        SetEditingEnabled(CanEditDocument);
        RefreshDocumentCommandState();
        RefreshEditMenuState();
        RefreshPlaybackMenuState();
        // Missing Effect Type is an expected, user-fixable authoring state.
        // Keep its guidance visible without styling it as a red system error.
        SetStatus(message, !ChartTestPlay.IsPreviewSetupGuidance(message));
    }

    private void HandleAudioClipChanged(AudioClip clip)
    {
        if (!clip)
        {
            return;
        }

        string path = chartCore?.CurrentAudioFilePath;
        SetStatus(string.IsNullOrWhiteSpace(path)
            ? $"Music loaded: {clip.name}"
            : $"Music loaded: {Path.GetFileName(path)}", false);
    }

    private void HandleAudioLoadFailed(string message)
    {
        SetStatus(message, true);
    }

    private void RefreshDocumentCommandState()
    {
        bool canEdit = CanEditDocument;
        newChartButton?.SetEnabled(canEdit);
        openChartButton?.SetEnabled(canEdit);
        openMusicButton?.SetEnabled(canEdit);
        saveChartButton?.SetEnabled(canEdit);
        saveAsChartButton?.SetEnabled(canEdit);
        exportRuntimeButton?.SetEnabled(canEdit);
    }

    private void RefreshEditMenuState()
    {
        bool canEdit = CanEditDocument;
        undoButton.SetEnabled(canEdit && ChartEditHistory.CanUndo);
        redoButton.SetEnabled(canEdit && ChartEditHistory.CanRedo);
        deleteButton.SetEnabled(
            canEdit &&
            selectionController != null &&
            selectionController.SelectedNoteObjects.Count > 0);
    }

    private void RefreshViewMenuState()
    {
        bool guidesVisible = !guideGenerate || guideGenerate.GuidesVisible;
        showGuidesButton.text = guidesVisible
            ? "[x] Show Guides"
            : "[ ] Show Guides";
        snapGuidesButton.text = ChartPlacementController.UseYClamp
            ? "[x] Snap to Guides"
            : "[ ] Snap to Guides";
    }

    private void RefreshPlaybackMenuState()
    {
        bool isPlaying = chartCore && chartCore.IsTestPlaying;
        startTestPlayButton.SetEnabled(chartCore && !isPlaying);
        endTestPlayButton.SetEnabled(chartCore && isPlaying);
        manualTestPlayButton.SetEnabled(manualTestPlay && chartCore && !isPlaying && !manualTestPlay.IsRunning);

        bool canChangeDelay = chartCore && !isPlaying;
        double delayMs = chartCore ? chartCore.AudioDelayMs : 0d;
        audioDelayUpButton.SetEnabled(
            canChangeDelay && delayMs < ChartMakerAudioDelay.MaximumMs);
        audioDelayDownButton.SetEnabled(
            canChangeDelay && delayMs > ChartMakerAudioDelay.MinimumMs);
        audioDelayAutoButton.SetEnabled(canChangeDelay);
        audioDelayUpButton.text =
            $"Audio Delay +{ChartMakerAudioDelay.StepMs:0} ms (now {delayMs:0.#} ms)";
        audioDelayAutoButton.text =
            $"Audio Delay: Auto ({ChartMakerAudioDelay.AutoMs():0.#} ms)";
    }

    // These keep the menu open so the value can be stepped several times.
    private void HandleAudioDelayUpRequested()
    {
        chartCore.SetAudioDelayMs(
            chartCore.AudioDelayMs + ChartMakerAudioDelay.StepMs);
        RefreshPlaybackMenuState();
    }

    private void HandleAudioDelayDownRequested()
    {
        chartCore.SetAudioDelayMs(
            chartCore.AudioDelayMs - ChartMakerAudioDelay.StepMs);
        RefreshPlaybackMenuState();
    }

    private void HandleAudioDelayAutoRequested()
    {
        chartCore.ResetAudioDelayToAuto();
        RefreshPlaybackMenuState();
    }

    private void HandleNewRequested()
    {
        if (!TryRequireDocumentEditing("create a new chart"))
        {
            return;
        }
        RequestDestructiveAction(PendingFileAction.NewChart);
    }

    private void HandleOpenRequested()
    {
        if (pendingFileAction != PendingFileAction.None ||
            !TryRequireDocumentEditing("open another chart"))
        {
            return;
        }
        RequestDestructiveAction(PendingFileAction.OpenChart);
    }

    private void HandleOpenMusicRequested()
    {
        if (pendingFileAction != PendingFileAction.None)
        {
            return;
        }

        HideMenus();

        if (!TryRequireDocumentEditing("open music"))
        {
            return;
        }

        if (!chartCore)
        {
            SetStatus("Open Music is unavailable because ChartCore was not found.",
                true);
            Debug.LogError("ChartCore was not found.", this);
            return;
        }

        string filePath = ChartFileDialog.OpenAudioFile(
            chartCore.CurrentAudioFilePath);

        if (!string.IsNullOrWhiteSpace(filePath) &&
            !chartCore.LoadAudioFile(filePath))
        {
            SetStatus("The selected music could not start loading.", true);
            Debug.LogWarning(
                "The selected music could not start loading.",
                this);
        }
        else if (!string.IsNullOrWhiteSpace(filePath))
        {
            SetStatus($"Loading music: {Path.GetFileName(filePath)}", false);
        }
    }

    private void HandleSaveRequested()
    {
        HideMenus();
        if (!TryRequireDocumentEditing("save the chart"))
        {
            return;
        }
        TrySaveCurrentChart();
    }

    private void HandleSaveAsRequested()
    {
        HideMenus();
        if (!TryRequireDocumentEditing("save the chart"))
        {
            return;
        }
        TrySaveChartAs();
    }

    private void HandleExportRuntimeRequested()
    {
        HideMenus();
        if (!TryRequireDocumentEditing("export the chart"))
            return;
        if (!chartToFile)
        {
            SetStatus("Export failed: ChartToFile was not found.", true);
            return;
        }
        string initialPath = chartToFile.HasSavePath
            ? chartToFile.CurrentFilePath
            : Path.Combine(Application.persistentDataPath,
                "Charts", ChartToFile.DefaultChartFileName);
        initialPath = ChartMakerRuntimePackageExporter
            .DefaultOutputPath(initialPath);
        Directory.CreateDirectory(Path.GetDirectoryName(initialPath));
        string output = ChartFileDialog.SaveRuntimePackage(initialPath);
        if (string.IsNullOrWhiteSpace(output))
            return;
        try
        {
            chartToFile.ExportRuntimePackageToPath(output);
            SetStatus("Exported: " + Path.GetFileName(output), false);
        }
        catch (Exception exception)
        {
            SetStatus("Export failed: " + exception.Message, true);
            Debug.LogError("Runtime package export failed: " + exception,
                this);
        }
    }

    private void HandleExitRequested()
    {
        // Exit is the one file command that remains useful during Preview.
        // End the active session first so temporary camera/rule state is
        // disposed before an unsaved-changes prompt or application shutdown.
        if (chartCore && chartCore.IsTestPlaying)
        {
            chartCore.EndTestPlay();
        }

        RequestDestructiveAction(PendingFileAction.Exit);
    }

    private void RequestDestructiveAction(PendingFileAction action)
    {
        HideMenus();

        if (HasUnsavedChanges())
        {
            ShowUnsavedChangesDialog(action);
            return;
        }

        ExecuteFileAction(action);
    }

    private bool HasUnsavedChanges()
    {
        return chartToFile
            ? chartToFile.HasUnsavedChanges
            : ChartManager.ChartHolders.Count > 0;
    }

    private void ShowUnsavedChangesDialog(PendingFileAction action)
    {
        pendingFileAction = action;
        unsavedChangesMessage.text = action switch
        {
            PendingFileAction.NewChart =>
                "Save the current chart before creating a new one?",
            PendingFileAction.OpenChart =>
                "Save the current chart before opening another file?",
            PendingFileAction.Exit =>
                "Save the current chart before exiting?",
            _ => "Save the current chart?"
        };
        unsavedChangesOverlay.style.display = DisplayStyle.Flex;
    }

    private void HideUnsavedChangesDialog()
    {
        if (unsavedChangesOverlay != null)
        {
            unsavedChangesOverlay.style.display = DisplayStyle.None;
        }
    }

    private void HandleSavePendingAction()
    {
        if (!TrySaveCurrentChart())
        {
            return;
        }

        if (chartToFile && chartToFile.LastSaveNotices.Count > 0)
        {
            // The save left parts out. Stop here so the list can be read, and
            // undone, before the chart is replaced or the app closes.
            CancelPendingAction();
            return;
        }

        PendingFileAction action = pendingFileAction;
        CancelPendingAction();
        ExecuteFileAction(action);
    }

    private void HandleDiscardPendingAction()
    {
        PendingFileAction action = pendingFileAction;
        CancelPendingAction();
        ExecuteFileAction(action);
    }

    private void CancelPendingAction()
    {
        pendingFileAction = PendingFileAction.None;
        HideUnsavedChangesDialog();
    }

    private void ExecuteFileAction(PendingFileAction action)
    {
        switch (action)
        {
            case PendingFileAction.NewChart:
                CreateNewChart();
                break;
            case PendingFileAction.OpenChart:
                OpenChart();
                break;
            case PendingFileAction.Exit:
                ExitChartMaker();
                break;
        }
    }

    /// <summary>현재 선택과 채보 데이터를 비우고 저장 경로를 초기화합니다.</summary>
    private void CreateNewChart()
    {
        selectionController?.ClearSelection();
        ChartManager.ClearChart();
        ChartEditHistory.Clear();
        chartToFile?.ResetDocument();
        SetStatus("Created a new chart.", false);
        Debug.Log("Created a new chart.", this);
    }

    /// <summary>파일 대화상자에서 선택한 채보를 검증한 뒤 현재 편집 데이터로 엽니다.</summary>
    private void OpenChart()
    {
        if (!fileToChart)
        {
            Debug.LogError("FileToChart was not found.", this);
            return;
        }

        string filePath = ChartFileDialog.OpenChartFile(
            chartToFile?.CurrentFilePath);
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return;
        }

        if (!fileToChart.TryLoadFromPath(filePath, out _, out string error))
        {
            SetStatus($"Open failed: {error}", true);
            Debug.LogError($"Failed to open chart: {error}", this);
            return;
        }

        ChartEditHistory.Clear();
        ChartOpened?.Invoke();
        bool loadingMusic = fileToChart.TryLoadRememberedAudio(filePath);
        SetStatus($"Opened: {Path.GetFileName(filePath)}" +
            (loadingMusic ? " (loading its last music)" : string.Empty), false);
        Debug.Log($"Chart opened: {Path.GetFullPath(filePath)}", this);
    }

    private bool TrySaveCurrentChart()
    {
        if (!chartToFile)
        {
            SetStatus("Save failed: ChartToFile was not found.", true);
            Debug.LogError("ChartToFile was not found.", this);
            return false;
        }

        if (!chartToFile.HasSavePath)
        {
            return TrySaveChartAs();
        }

        if (!chartToFile.TrySaveToPath(
                chartToFile.CurrentFilePath,
                out string error))
        {
            SetStatus($"Save failed: {error}", true);
            Debug.LogError($"Failed to save chart: {error}", this);
            return false;
        }

        ReportSaved();
        return true;
    }

    /// <summary>새 경로를 선택해 채보를 저장하고 이후 Save 대상 경로로 유지합니다.</summary>
    private bool TrySaveChartAs()
    {
        if (!chartToFile)
        {
            SetStatus("Save failed: ChartToFile was not found.", true);
            Debug.LogError("ChartToFile was not found.", this);
            return false;
        }

        string initialPath = chartToFile.HasSavePath
            ? chartToFile.CurrentFilePath
            : Path.Combine(
                Application.persistentDataPath,
                "Charts",
                ChartToFile.DefaultChartFileName);
        string filePath = ChartFileDialog.SaveChartFile(initialPath);

        if (string.IsNullOrWhiteSpace(filePath))
        {
            return false;
        }

        filePath = Path.ChangeExtension(
            filePath,
            ChartToFile.ChartFileExtension);

        if (!chartToFile.TrySaveToPath(filePath, out string error))
        {
            SetStatus($"Save failed: {error}", true);
            Debug.LogError($"Failed to save chart: {error}", this);
            return false;
        }

        ReportSaved();
        return true;
    }

    private bool CanEditDocument => !chartCore || (!chartCore.IsTestPlaying && !chartCore.IsManualTestPlaying);

    private bool TryRequireDocumentEditing(string action)
    {
        if (CanEditDocument)
        {
            return true;
        }

        HideMenus();
        SetStatus(chartCore.IsManualTestPlaying
            ? $"Close Manual Test Play before you {action}."
            : $"Stop In-Game Test Play before you {action}.", true);
        return false;
    }

    private void SetEditingEnabled(bool value)
    {
        if (inputRouter)
        {
            inputRouter.SetEditingEnabled(value);
        }
        else if (!value && placementController)
        {
            placementController.SetCurrentTool(ChartToolType.None);
        }

        if (!value)
        {
            selectionController?.ClearSelection();
        }
    }

    private void ReportSaved()
    {
        string fileName = Path.GetFileName(chartToFile.CurrentFilePath);
        IReadOnlyList<string> notices = chartToFile.LastSaveNotices;
        Debug.Log($"Chart saved: {chartToFile.CurrentFilePath}", this);

        if (notices.Count == 0)
        {
            SetStatus($"Saved: {fileName}", false);
            return;
        }

        SetStatus($"Saved with {notices.Count} change(s): {fileName}", true);
        ShowSaveNotices(notices);
    }

    /// <summary>Lists what a save changed or left out, so nothing disappears silently.</summary>
    private void ShowSaveNotices(IReadOnlyList<string> notices)
    {
        if (unsavedChangesOverlay == null || unsavedChangesOverlay.parent == null)
        {
            return;
        }

        // The document can rebuild its tree; a dialog left on the old one is stale.
        if (saveNoticeOverlay == null ||
            saveNoticeOverlay.parent != unsavedChangesOverlay.parent)
        {
            saveNoticeOverlay = new VisualElement { name = "save-notice-overlay" };
            saveNoticeOverlay.AddToClassList("modal-overlay");
            var dialog = new VisualElement();
            dialog.AddToClassList("modal-dialog");
            dialog.style.width = 620;
            var title = new Label("Saved with changes");
            title.AddToClassList("modal-title");
            var intro = new Label(
                "These parts broke a save rule, so they were changed or left out " +
                "of the file and of the chart. Undo brings them back. The previous " +
                "version of the file, if there was one, is kept as .rd.bak.");
            intro.AddToClassList("modal-message");
            var scroll = new ScrollView { name = "save-notice-scroll" };
            scroll.style.maxHeight = 320;
            saveNoticeList = new Label { name = "save-notice-list" };
            saveNoticeList.AddToClassList("modal-message");
            scroll.Add(saveNoticeList);
            var actions = new VisualElement();
            actions.AddToClassList("modal-actions");
            var close = new Button(() =>
                saveNoticeOverlay.style.display = DisplayStyle.None)
            {
                name = "save-notice-close-button",
                text = "OK"
            };
            close.AddToClassList("modal-button");
            close.AddToClassList("primary-button");
            actions.Add(close);
            dialog.Add(title);
            dialog.Add(intro);
            dialog.Add(scroll);
            dialog.Add(actions);
            saveNoticeOverlay.Add(dialog);
            unsavedChangesOverlay.parent.Add(saveNoticeOverlay);
        }

        saveNoticeList.text = string.Join("\n", notices);
        saveNoticeOverlay.style.display = DisplayStyle.Flex;
    }

    private void SetStatus(string message, bool isError)
    {
        if (documentStatusLabel == null)
        {
            return;
        }

        string normalized = string.IsNullOrWhiteSpace(message)
            ? "Ready"
            : message.Trim();
        documentStatusLabel.text = normalized;
        documentStatusLabel.tooltip = normalized;
        documentStatusLabel.EnableInClassList(
            "document-status-error",
            isError && !string.IsNullOrWhiteSpace(message));
    }

    private static void ExitChartMaker()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private enum PendingFileAction
    {
        None = 0,
        NewChart = 1,
        OpenChart = 2,
        Exit = 3
    }

    private enum TopMenuType
    {
        None = 0,
        File = 1,
        Edit = 2,
        View = 3,
        Playback = 4
    }
}
