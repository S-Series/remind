using System;
using System.Collections;
using System.Collections.Generic;
using REmind.Common.UI;
using REmind.Gameplay.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace REmind.Gameplay
{
    /// <summary>
    /// The one settings modal for Home, Music Select and Pause. Rows come from
    /// GameSettingsItems; this class only lays them out, saves and navigates.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SettingsPopupController : MonoBehaviour
    {
        [SerializeField] private NavigationScope scope;
        [Tooltip("Used when the opening screen has no menu navigation (Music Select).")]
        [SerializeField] private MenuNavigationController ownNavigation;
        [SerializeField] private OverlayPresentation presentation;
        [SerializeField] private RectTransform tabContainer;
        [SerializeField] private Button tabTemplate;
        [SerializeField] private RectTransform rowContainer;
        [SerializeField] private SettingsRowView rowTemplate;
        [SerializeField] private ScrollRect scroll;
        [Tooltip("Optional. Renamed while the popup shows only the play options.")]
        [SerializeField] private TMP_Text heading;
        [SerializeField] private TMP_Text description;
        [SerializeField] private TMP_Text status;
        [SerializeField] private Button closeButton;
        [SerializeField] private Color tabNormal = new(0.65f, 0.7f, 0.84f);
        [SerializeField] private Color tabSelected = new(0.93f, 0.94f, 1f);

        private readonly List<string> categories = new();
        private readonly List<Button> tabs = new();
        private readonly List<SettingsRowView> rows = new();
        private GameSettings settings;
        private IReadOnlyList<SettingItem> items;
        private Action changed;
        private MenuNavigationController navigation;
        private int category;
        private bool open;
        private int closedFrame = -10;
        private int pendingLane = -1;
        private int captureStartFrame;
        private int captureEndFrame = -1;
        private Coroutine restoreNavigation;
        private bool optionsOnly;
        private int openFrame;
        private bool resetArmed;
        private float resetArmedUntil;
        private string pendingStatus;
        private OffsetCalibration calibration;
        private AudioSource clickSource;
        private double calibrationDspStart;
        private double inputToDsp;
        private int calibrationStartFrame;

        public bool IsOpen => open && gameObject.activeInHierarchy;
        /// <summary>True while open and on the frame after closing, so the Esc
        /// that closed the popup cannot also act on the screen beneath it.</summary>
        public bool BlocksInput => open || Time.frameCount <= closedFrame + 1;
        public bool IsCapturingKey => pendingLane >= 0;
        /// <summary>True while the offset click is playing; music should stay quiet.</summary>
        public bool IsCalibrating => calibration != null;
        public string CurrentCategory =>
            category >= 0 && category < categories.Count ? categories[category] : null;
        public IReadOnlyList<SettingsRowView> VisibleRows => rows.FindAll(
            row => row.gameObject.activeSelf);

        private bool CanEdit => open && pendingLane < 0 && calibration == null &&
            (!presentation || presentation.IsInteractive);

        /// <summary>
        /// Opens over the host navigation, or over its own when host is null.
        /// Pass onlyIds to show just those rows (the song select options panel).
        /// </summary>
        public bool Open(GameSettings target, MenuNavigationController host,
            Action onChanged = null, IReadOnlyList<string> onlyIds = null)
        {
            if (open || target == null || !scope) return false;
            MenuNavigationController next = host ? host : ownNavigation;
            if (!next) return false;
            if (!presentation) presentation = GetComponent<OverlayPresentation>();

            settings = target;
            changed = onChanged;
            navigation = next;
            open = true;
            captureEndFrame = -1;
            gameObject.SetActive(true);
            optionsOnly = onlyIds != null;
            openFrame = Time.frameCount;
            resetArmed = false;
            items = GameSettingsItems.Build(settings, BeginKeyCapture,
                OpenSystemSound, DisplaySettingsApplier.AvailableResolutions(),
                BeginCalibration, RequestResetAll);
            if (optionsOnly)
            {
                var only = new List<SettingItem>();
                foreach (SettingItem item in items)
                    foreach (string id in onlyIds)
                        if (item.Id == id) only.Add(item);
                items = only;
            }
            // Prefabs built before the heading field existed find it by name.
            if (!heading)
            {
                Transform found = transform.Find("SettingsPanel/Heading");
                if (found) heading = found.GetComponent<TMP_Text>();
            }
            if (heading)
                heading.text = optionsOnly ? "OPTIONS  ·  플레이 옵션"
                    : "SETTINGS  ·  설정";
            BuildTabs();
            BindShortcuts();
            scope.BindController(navigation);
            ShowCategory(0, false);
            navigation.Push(scope);
            SetStatus("변경 사항은 즉시 저장됩니다.");
            if (presentation) presentation.PlayOpen();
            return true;
        }

        public void RequestClose()
        {
            if (calibration != null)
            {
                EndCalibration("자동 보정을 취소했습니다.");
                return;
            }
            if (pendingLane >= 0)
            {
                EndKeyCapture("키 변경을 취소했습니다.");
                return;
            }
            if (!open || Time.frameCount == captureEndFrame) return;
            if (presentation && presentation.IsClosing) return;
            CancelNavigationRestore();
            scope.SetNavigationActive(false);
            if (presentation) presentation.PlayClose(CompleteClose);
            else CompleteClose();
        }

        public void SelectCategory(int index)
        {
            if (!open || pendingLane >= 0 || calibration != null || index < 0 ||
                index >= categories.Count) return;
            ShowCategory(index, true);
        }

        /// <summary>Changes a visible row by ID. Used by input and the smoke runner.</summary>
        public bool StepItem(string id, int direction)
        {
            SettingsRowView row = FindRow(id);
            if (!row || !CanEdit) return false;
            Step(row, direction);
            return true;
        }

        public bool ActivateItem(string id)
        {
            SettingsRowView row = FindRow(id);
            if (!row || !CanEdit) return false;
            Submit(row);
            return true;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (!open || keyboard == null) return;
            if (pendingLane >= 0)
            {
                if (Time.frameCount != captureStartFrame) CaptureKey(keyboard);
                return;
            }
            if (calibration != null)
            {
                UpdateCalibration(keyboard);
                return;
            }
        }

        private void BindShortcuts()
        {
            // The right Shift that opened the options panel also closes it.
            scope.SetShortcut(MenuAction.PlayOptions, () =>
            {
                if (optionsOnly && AcceptsShortcut) RequestClose();
            });
            scope.SetShortcut(MenuAction.PreviousTab, () => StepCategory(-1));
            scope.SetShortcut(MenuAction.NextTab, () => StepCategory(1));
        }

        // The key that just finished a lane binding or a calibration is not a shortcut.
        private bool AcceptsShortcut => CanEdit &&
            Time.frameCount != captureEndFrame && Time.frameCount != openFrame;

        private void StepCategory(int direction)
        {
            if (!AcceptsShortcut || categories.Count < 2) return;
            SelectCategory((category + direction + categories.Count) %
                categories.Count);
        }

        private void OnEnable() =>
            SceneManager.activeSceneChanged += OnActiveSceneChanged;

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            if (!open) return;
            if (presentation) presentation.ForceHide();
            ReleaseNavigation();
        }

        private void OnActiveSceneChanged(Scene previous, Scene next)
        {
            if (!open) return;
            if (presentation) presentation.ForceHide();
            CompleteClose();
        }

        private void BuildTabs()
        {
            categories.Clear();
            foreach (string name in GameSettingsItems.Categories)
                foreach (SettingItem item in items)
                    if (item.Category == name)
                    {
                        categories.Add(name);
                        break;
                    }
            for (int i = 0; i < categories.Count; i++)
            {
                if (i >= tabs.Count)
                {
                    Button created = Instantiate(tabTemplate, tabContainer, false);
                    int index = i;
                    created.onClick.AddListener(() => SelectCategory(index));
                    tabs.Add(created);
                }
                Button tab = tabs[i];
                tab.name = "Tab " + categories[i];
                tab.gameObject.SetActive(true);
                TMP_Text caption = tab.GetComponentInChildren<TMP_Text>(true);
                if (caption) caption.text = categories[i];
            }
            for (int i = categories.Count; i < tabs.Count; i++)
                tabs[i].gameObject.SetActive(false);
            if (tabTemplate) tabTemplate.gameObject.SetActive(false);
        }

        private void ShowCategory(int index, bool focusTab)
        {
            category = index;
            string name = categories[index];
            var nodes = new List<NavigationNode>();
            for (int i = 0; i < categories.Count; i++)
            {
                NavigationNode node = tabs[i].GetComponent<NavigationNode>();
                node.SetGridPosition(0, i);
                nodes.Add(node);
                TMP_Text caption = tabs[i].GetComponentInChildren<TMP_Text>(true);
                if (caption) caption.color = i == index ? tabSelected : tabNormal;
            }

            NavigationNode activeTab = nodes[index];
            NavigationNode firstRow = null;
            NavigationNode lastRow = null;
            int used = 0;
            foreach (SettingItem item in items)
            {
                if (item.Category != name || !item.IsVisible) continue;
                if (used >= rows.Count)
                {
                    SettingsRowView created = Instantiate(rowTemplate,
                        rowContainer, false);
                    rows.Add(created);
                }
                SettingsRowView row = rows[used++];
                row.name = "Row " + item.Id;
                row.gameObject.SetActive(true);
                row.Bind(item, Step, Submit, ShowDescription);
                NavigationNode node = row.GetComponent<NavigationNode>();
                node.SetGridPosition(used, 0);
                node.SetExplicitNeighbours(firstRow ? null : activeTab,
                    null, null, null);
                firstRow = firstRow ? firstRow : node;
                lastRow = node;
                nodes.Add(node);
            }
            resetArmed = false;
            for (int i = used; i < rows.Count; i++)
                rows[i].gameObject.SetActive(false);
            if (rowTemplate) rowTemplate.gameObject.SetActive(false);

            // Every tab drops into the first row, whatever its column.
            foreach (NavigationNode tab in nodes.GetRange(0, categories.Count))
                tab.SetExplicitNeighbours(null, firstRow, null, null);
            if (closeButton)
            {
                NavigationNode closeNode = closeButton.GetComponent<NavigationNode>();
                closeNode.SetGridPosition(used + 1, 0);
                closeNode.SetExplicitNeighbours(lastRow ? lastRow : activeTab,
                    null, null, null);
                nodes.Add(closeNode);
            }
            scope.SetNodes(nodes, focusTab ? activeTab : firstRow ? firstRow : activeTab);
            if (scroll) scroll.verticalNormalizedPosition = 1f;
            ShowDescription(null);
            if (focusTab && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(activeTab.gameObject);
        }

        private void Step(SettingsRowView row, int direction)
        {
            if (!CanEdit) return;
            Apply(() => row.Item.Step(direction));
        }

        private void Submit(SettingsRowView row)
        {
            if (!CanEdit) return;
            Apply(() => row.Item.Activate());
        }

        private void Apply(Action change)
        {
            try
            {
                change();
                if (pendingLane >= 0 || calibration != null) return;
                settings.Save();
                changed?.Invoke();
                SetStatus(pendingStatus ?? "저장했습니다.");
                pendingStatus = null;
            }
            catch (Exception exception)
            {
                SetStatus(exception.Message);
                Debug.LogError("Could not save Game settings: " +
                    exception.Message, this);
            }
            RefreshRows();
        }

        private void RefreshRows()
        {
            foreach (SettingsRowView row in rows)
                if (row.gameObject.activeSelf && !row.Item.IsVisible)
                {
                    // A row disappeared (legacy Space Tap turned off): relayout.
                    ShowCategory(category, false);
                    navigation?.FocusActive();
                    return;
                }
            foreach (SettingsRowView row in rows)
                if (row.gameObject.activeSelf) row.Refresh();
        }

        private void ShowDescription(SettingsRowView row)
        {
            if (description)
                description.text = row ? row.Item.Description
                    : "Q / E 로 분류를 바꾸고, ← / → 로 값을 바꿉니다.";
            if (row) KeepVisible((RectTransform)row.transform);
        }

        private void KeepVisible(RectTransform target)
        {
            if (!scroll || !scroll.content || !scroll.viewport) return;
            Canvas.ForceUpdateCanvases();
            RectTransform content = scroll.content;
            float viewport = scroll.viewport.rect.height;
            Vector3 local = content.InverseTransformPoint(
                target.TransformPoint(target.rect.center));
            float top = -local.y - target.rect.height * 0.5f;
            float bottom = top + target.rect.height;
            float offset = content.anchoredPosition.y;
            if (top < offset) offset = top;
            else if (bottom > offset + viewport) offset = bottom - viewport;
            offset = Mathf.Clamp(offset, 0f,
                Mathf.Max(0f, content.rect.height - viewport));
            content.anchoredPosition = new Vector2(content.anchoredPosition.x,
                offset);
        }

        private void BeginKeyCapture(int lane)
        {
            if (restoreNavigation != null) return;
            pendingLane = lane;
            captureStartFrame = Time.frameCount;
            scope.SetNavigationActive(false);
            if (presentation) presentation.BlockInteraction();
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(null);
            SetStatus("레인 " + (lane + 1) +
                "에 쓸 키를 누르세요. ESC로 취소합니다. 레인마다 다른 키가 필요합니다.");
        }

        private void CaptureKey(Keyboard keyboard)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                EndKeyCapture("키 변경을 취소했습니다.");
                return;
            }
            foreach (KeyControl key in keyboard.allKeys)
            {
                if (!key.wasPressedThisFrame) continue;
                try
                {
                    settings.SetLaneBinding(pendingLane, "<Keyboard>/" + key.name);
                    settings.Save();
                    changed?.Invoke();
                    EndKeyCapture("레인 " + (pendingLane + 1) + " 키를 저장했습니다.");
                }
                catch (Exception exception)
                {
                    SetStatus(exception.Message);
                }
                return;
            }
        }

        private void RequestResetAll()
        {
            // A second press within three seconds confirms.
            if (!resetArmed || Time.unscaledTime > resetArmedUntil)
            {
                resetArmed = true;
                resetArmedUntil = Time.unscaledTime + 3f;
                pendingStatus = "한 번 더 누르면 모든 설정을 초기화합니다.";
                return;
            }
            resetArmed = false;
            settings.ResetAll();
            pendingStatus = "모든 설정을 초기화했습니다.";
        }

        private void BeginCalibration()
        {
            if (restoreNavigation != null) return;
            AudioClip click = CreateClick();
            calibration = new OffsetCalibration(
                click.samples * 1000d / click.frequency);
            calibrationStartFrame = Time.frameCount;
            scope.SetNavigationActive(false);
            if (presentation) presentation.BlockInteraction();
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(null);

            // Same input-to-audio mapping the game uses for judgement.
            double dspNow = AudioSettings.dspTime;
            inputToDsp = dspNow - Time.realtimeSinceStartupAsDouble;
            calibrationDspStart = dspNow + 1d;
            if (!clickSource)
            {
                clickSource = gameObject.AddComponent<AudioSource>();
                clickSource.playOnAwake = false;
                clickSource.loop = true;
                clickSource.ignoreListenerPause = true;
            }
            clickSource.clip = click;
            clickSource.PlayScheduled(calibrationDspStart);
            SetStatus(CalibrationProgress());
        }

        // One beat long and looped, so every click is sample-accurate.
        private static AudioClip CreateClick()
        {
            int rate = AudioSettings.outputSampleRate;
            var data = new float[rate / 2];
            int length = rate / 40;
            for (int i = 0; i < length; i++)
                data[i] = Mathf.Sin(2f * Mathf.PI * 1000f * i / rate) *
                    (1f - (float)i / length) * 0.8f;
            AudioClip clip = AudioClip.Create("Offset Click", data.Length, 1,
                rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void UpdateCalibration(Keyboard keyboard)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                EndCalibration("자동 보정을 취소했습니다.");
                return;
            }
            if (Time.frameCount == calibrationStartFrame) return;
            bool pressed = false;
            foreach (KeyControl key in keyboard.allKeys)
                pressed |= key.wasPressedThisFrame;
            if (!pressed) return;

            calibration.AddTap((keyboard.lastUpdateTime + inputToDsp -
                calibrationDspStart) * 1000d);
            if (!calibration.IsComplete)
            {
                SetStatus(CalibrationProgress());
                return;
            }
            double result = calibration.ResultMs;
            try
            {
                settings.SetJudgementOffsetMs(result);
                settings.Save();
                changed?.Invoke();
                EndCalibration("오디오 오프셋을 " +
                    GameSettingsItems.FormatMs(result) + "로 맞췄습니다.");
            }
            catch (Exception exception)
            {
                EndCalibration(exception.Message);
            }
        }

        private string CalibrationProgress() =>
            "박자 소리에 맞춰 아무 키나 누르세요.  " + calibration.TapCount +
            " / " + OffsetCalibration.RequiredTaps + "   ESC로 취소합니다.";

        private void EndCalibration(string message)
        {
            calibration = null;
            if (clickSource) clickSource.Stop();
            captureEndFrame = Time.frameCount;
            RefreshRows();
            SetStatus(message);
            CancelNavigationRestore();
            restoreNavigation = StartCoroutine(RestoreNavigationAfterInput());
        }

        private void EndKeyCapture(string message)
        {
            pendingLane = -1;
            captureEndFrame = Time.frameCount;
            RefreshRows();
            SetStatus(message);
            CancelNavigationRestore();
            restoreNavigation = StartCoroutine(RestoreNavigationAfterInput());
        }

        private IEnumerator RestoreNavigationAfterInput()
        {
            // The UI input module may still deliver this frame's Submit/Cancel.
            // Keep selection empty until that frame and the next have passed.
            int restoreFrame = captureEndFrame + 2;
            while (Time.frameCount < restoreFrame) yield return null;
            restoreNavigation = null;
            if (!open || pendingLane >= 0 || calibration != null) yield break;
            scope.SetNavigationActive(true);
            navigation?.FocusActive();
        }

        private void CancelNavigationRestore()
        {
            if (restoreNavigation != null) StopCoroutine(restoreNavigation);
            restoreNavigation = null;
        }

        private void OpenSystemSound()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            Application.OpenURL("ms-settings:sound");
#else
            SetStatus("시스템 설정에서 기본 출력 장치를 바꿔주세요.");
#endif
        }

        private void CompleteClose()
        {
            ReleaseNavigation();
            gameObject.SetActive(false);
        }

        private void ReleaseNavigation()
        {
            CancelNavigationRestore();
            pendingLane = -1;
            calibration = null;
            if (clickSource) clickSource.Stop();
            if (navigation)
            {
                if (navigation == ownNavigation) navigation.Clear();
                else if (navigation.ActiveScope == scope) navigation.Pop();
            }
            scope.BindController(null);
            navigation = null;
            open = false;
            closedFrame = Time.frameCount;
        }

        private SettingsRowView FindRow(string id) => rows.Find(row =>
            row.gameObject.activeSelf && row.Item != null && row.Item.Id == id);

        private void SetStatus(string message)
        {
            if (status) status.text = message;
        }
    }
}
