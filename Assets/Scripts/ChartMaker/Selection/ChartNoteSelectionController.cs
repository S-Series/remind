using REmind.Charting;
using System;
using System.Collections.Generic;
using REmind.Data;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class ChartNoteSelectionController : MonoBehaviour
{
    private const int SelectionCategoryCount = 10;
    private const int MeasureCount = ChartHolder.MeasureCount;

    [SerializeField] private ChartMakerInputRouter inputRouter;
    [SerializeField] private ChartPlacementController placementController;
    [SerializeField] private Transform leftNoteField;
    [SerializeField] private Transform middleNoteField;
    [SerializeField] private Transform rightNoteField;
    [SerializeField] private Transform specialNoteField;
    [SerializeField] private LayerMask noteLayerMask = ~0;

    private readonly List<GameObject> selectedNoteObjects =
        new List<GameObject>();
    private readonly List<ChartNoteSelectable> selectedTargets =
        new List<ChartNoteSelectable>();
    private readonly List<SelectionCandidate> clickCandidates =
        new List<SelectionCandidate>();
    private SpriteRenderer selectionBox;
    private Sprite selectionBoxSprite;

    public IReadOnlyList<GameObject> SelectedNoteObjects => selectedNoteObjects;
    public event Action<IReadOnlyList<GameObject>> SelectionChanged;

    internal readonly struct SelectedNote
    {
        internal readonly int Position, Line;
        internal readonly NoteType Type;
        internal readonly NoteHandleType Handle;
        internal readonly bool SecondKnob;

        internal SelectedNote(ChartHolder holder, int line, NoteType type, NoteHandleType handle)
        {
            Position = holder.AbsoluteChartPosition;
            Line = line;
            Type = type;
            Handle = handle;
            SecondKnob = ChartManager.GetHolder(Position)?.secondKnobPoint == holder;
        }
    }

    internal SelectedNote[] CaptureSelection()
    {
        var result = new List<SelectedNote>();
        foreach (GameObject view in selectedNoteObjects)
            if (ChartManager.TryGetNoteData(view, out ChartHolder holder, out int line,
                    out NoteType type, out NoteHandleType handle, out _))
                result.Add(new SelectedNote(holder, line, type, handle));
        return result.ToArray();
    }

    internal void RestoreSelection(SelectedNote[] notes)
    {
        ClearSelectionVisuals();
        foreach (Transform field in new[] { leftNoteField, middleNoteField, rightNoteField, specialNoteField })
        foreach (ChartNoteSelectable target in field.GetComponentsInChildren<ChartNoteSelectable>())
        {
            if (!ChartManager.TryGetNoteData(target.gameObject, out ChartHolder holder,
                    out int line, out NoteType type, out NoteHandleType handle, out _)) continue;
            foreach (SelectedNote selected in notes)
                if (selected.Position == holder.AbsoluteChartPosition && selected.Line == line &&
                    selected.Type == type && selected.Handle == handle &&
                    selected.SecondKnob == (ChartManager.GetHolder(selected.Position)?.secondKnobPoint == holder))
                {
                    AddSelectedObject(target.gameObject);
                    break;
                }
        }
        SelectionChanged?.Invoke(selectedNoteObjects);
    }

    private void Awake()
    {
        if (!inputRouter)
        {
            inputRouter = GetComponent<ChartMakerInputRouter>();
        }

        if (!placementController)
        {
            placementController = GetComponent<ChartPlacementController>();
        }

        if (!leftNoteField ||
            !middleNoteField ||
            !rightNoteField ||
            !specialNoteField)
        {
            Debug.LogError(
                "ChartNoteSelectionController requires all four Note Fields.",
                this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (inputRouter)
        {
            inputRouter.CancelRequested += ClearSelection;
            inputRouter.DeleteRequested += DeleteSelection;
            inputRouter.EditSelectedNoteRequested += EditSelectedNote;
            inputRouter.MoveSelectionRequested += MoveSelection;
        }
    }

    private void OnDisable()
    {
        if (inputRouter)
        {
            inputRouter.CancelRequested -= ClearSelection;
            inputRouter.DeleteRequested -= DeleteSelection;
            inputRouter.EditSelectedNoteRequested -= EditSelectedNote;
            inputRouter.MoveSelectionRequested -= MoveSelection;
        }

        ClearSelection();
    }

    /// <summary>
    /// 입력 영역의 정규화 좌표를 실제 Note Field 좌표로 변환해 노트를 선택합니다.
    /// </summary>
    public bool TrySelectAt(
        Vector2 normalizedPosition,
        bool? positionCorrection,
        bool useSpecialField = false)
    {
        return TrySelectAtCore(normalizedPosition, positionCorrection, useSpecialField, false);
    }

    internal bool TrySelectForDragAt(Vector2 normalizedPosition, bool? positionCorrection, bool useSpecialField)
    {
        return TrySelectAtCore(normalizedPosition, positionCorrection, useSpecialField, true);
    }

    private bool TrySelectAtCore(Vector2 normalizedPosition, bool? positionCorrection,
        bool useSpecialField, bool preserveSelection)
    {
        if (!enabled || !CanEditChart)
        {
            return false;
        }

        ChartNoteSelectable selectedCandidate = FindCandidateAt(
            normalizedPosition, positionCorrection, useSpecialField, preserveSelection);

        if (selectedCandidate)
        {
            Select(selectedCandidate);
            return true;
        }

        ClearSelection();
        return false;
    }

    /// <summary>Returns the already-selected note under the pointer without changing the selection.</summary>
    internal ChartNoteSelectable FindSelectedNoteAt(Vector2 normalizedPosition,
        bool? positionCorrection, bool useSpecialField)
    {
        if (!enabled || !CanEditChart)
        {
            return null;
        }

        ChartNoteSelectable candidate = FindCandidateAt(
            normalizedPosition, positionCorrection, useSpecialField, true);
        return candidate && candidate.IsSelected ? candidate : null;
    }

    /// <summary>True when any selectable note collider lies under the pointer.</summary>
    internal bool HasNoteAt(Vector2 normalizedPosition, bool? positionCorrection, bool useSpecialField)
    {
        return enabled && CanEditChart &&
            FindCandidateAt(normalizedPosition, positionCorrection, useSpecialField, true);
    }

    private ChartNoteSelectable FindCandidateAt(Vector2 normalizedPosition,
        bool? positionCorrection, bool useSpecialField, bool preserveSelection)
    {
        Transform noteField = useSpecialField
            ? specialNoteField
            : GetNoteField(positionCorrection);
        Vector2 localPosition =
            ChartPlacementController.NormalizedToNoteFieldPosition(
                normalizedPosition);
        Vector2 worldPosition = noteField.TransformPoint(localPosition);
        Physics2D.SyncTransforms();
        Collider2D[] hits = Physics2D.OverlapPointAll(
            worldPosition,
            noteLayerMask);
        clickCandidates.Clear();

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            ChartNoteSelectable selectable = hit.GetComponentInParent<ChartNoteSelectable>();

            if (!selectable || selectable.IsLocked ||
                !selectable.transform.IsChildOf(noteField) ||
                GetSelectionRank(selectable.NoteType) < 0)
            {
                continue;
            }

            int clickPriority = 0;
            if (selectable.TryGetComponent(out NoteView noteView) &&
                noteView.TryGetClickPriority(hit, out int registeredPriority))
                clickPriority = registeredPriority;

            AddOrUpdateCandidate(
                selectable,
                hit,
                clickPriority,
                worldPosition);
        }

        ChartNoteSelectable selectedCandidate = null;
        if (preserveSelection)
            foreach (SelectionCandidate candidate in clickCandidates)
                if (candidate.Target.IsSelected) { selectedCandidate = candidate.Target; break; }
        if (!selectedCandidate) selectedCandidate = GetBestCandidate();
        clickCandidates.Clear();
        return selectedCandidate;
    }

    private void AddOrUpdateCandidate(
        ChartNoteSelectable target,
        Collider2D hit,
        int clickPriority,
        Vector2 clickPosition)
    {
        Renderer renderer = hit.GetComponent<Renderer>();

        if (!renderer)
        {
            renderer = target.GetComponentInChildren<Renderer>();
        }

        SortingGroup group = target.GetComponent<SortingGroup>();
        int sortingLayer = group && group.enabled ? group.sortingLayerID
            : renderer ? renderer.sortingLayerID : 0;
        int sortingOrder = group && group.enabled ? group.sortingOrder
            : renderer ? renderer.sortingOrder : 0;
        SelectionCandidate candidate = new SelectionCandidate(
            target,
            clickPriority,
            SortingLayer.GetLayerValueFromID(sortingLayer),
            sortingOrder,
            ((Vector2)hit.bounds.center - clickPosition).sqrMagnitude);

        for (int i = 0; i < clickCandidates.Count; i++)
        {
            if (clickCandidates[i].Target != target)
            {
                continue;
            }

            if (IsBetterHit(candidate, clickCandidates[i]))
            {
                clickCandidates[i] = candidate;
            }

            return;
        }

        clickCandidates.Add(candidate);
    }

    /// <summary>
    /// 기본 타입 순서 또는 현재 선택 타입의 다음 순서에서 가장 가까운 후보를 고릅니다.
    /// </summary>
    private ChartNoteSelectable GetBestCandidate()
    {
        if (clickCandidates.Count == 0)
        {
            return null;
        }

        ChartNoteSelectable currentCandidate = null;

        for (int i = 0; i < clickCandidates.Count; i++)
        {
            if (clickCandidates[i].Target.IsSelected)
            {
                currentCandidate = clickCandidates[i].Target;
                break;
            }
        }

        int startRank = 0;

        if (currentCandidate)
        {
            int currentRank = GetSelectionRank(currentCandidate.NoteType);

            if (currentRank >= 0)
            {
                startRank = (currentRank + 1) % SelectionCategoryCount;
            }
        }

        SelectionCandidate best = clickCandidates[0];

        for (int i = 1; i < clickCandidates.Count; i++)
        {
            SelectionCandidate candidate = clickCandidates[i];

            if (IsBetterCandidate(
                    candidate,
                    best,
                    startRank,
                    currentCandidate))
            {
                best = candidate;
            }
        }

        return best.Target;
    }

    private static bool IsBetterCandidate(
        SelectionCandidate candidate,
        SelectionCandidate current,
        int startRank,
        ChartNoteSelectable selectedTarget)
    {
        int candidateOffset = GetCyclicOffset(
            GetSelectionRank(candidate.Target.NoteType),
            startRank);
        int currentOffset = GetCyclicOffset(
            GetSelectionRank(current.Target.NoteType),
            startRank);

        if (candidateOffset != currentOffset)
        {
            return candidateOffset < currentOffset;
        }

        bool candidateWasSelected = candidate.Target == selectedTarget;
        bool currentWasSelected = current.Target == selectedTarget;

        if (candidateWasSelected != currentWasSelected)
        {
            return !candidateWasSelected;
        }

        if (IsBetterHit(candidate, current))
        {
            return true;
        }

        if (IsBetterHit(current, candidate))
        {
            return false;
        }

        return candidate.Target.GetInstanceID() <
            current.Target.GetInstanceID();
    }

    private static bool IsBetterHit(
        SelectionCandidate candidate,
        SelectionCandidate current)
    {
        if (candidate.ClickPriority != current.ClickPriority)
        {
            return candidate.ClickPriority > current.ClickPriority;
        }

        if (candidate.SortingLayerValue != current.SortingLayerValue)
        {
            return candidate.SortingLayerValue > current.SortingLayerValue;
        }

        if (candidate.SortingOrder != current.SortingOrder)
        {
            return candidate.SortingOrder > current.SortingOrder;
        }

        return candidate.DistanceSqr < current.DistanceSqr;
    }

    private static int GetCyclicOffset(int rank, int startRank)
    {
        return (rank - startRank + SelectionCategoryCount) %
            SelectionCategoryCount;
    }

    private static int GetSelectionRank(NoteType noteType)
    {
        return noteType switch
        {
            NoteType.Tap => 0,
            NoteType.Air => 1,
            NoteType.LongTap => 2,
            NoteType.Scratch => 3,
            NoteType.LongScratch => 3,
            NoteType.Speed => 4,
            NoteType.Effect => 5,
            NoteType.Camera => 6,
            NoteType.Marker => 7,
            NoteType.CenterTap => 8,
            NoteType.CenterHold => 8,
            NoteType.Knob => 9,
            _ => -1
        };
    }

    /// <summary>클릭된 노트 뷰를 받아 연결된 중앙·손 필드 노트를 함께 선택합니다.</summary>
    public bool OnNoteClicked(NoteView clickedNote)
    {
        if (!CanEditChart || !clickedNote ||
            !clickedNote.TryGetComponent(
                out ChartNoteSelectable selectable))
        {
            return false;
        }

        Select(selectable);
        return true;
    }

    public void ClearSelection()
    {
        if (!ClearSelectionVisuals())
        {
            return;
        }

        SelectionChanged?.Invoke(selectedNoteObjects);
    }

    /// <summary>이동 등으로 선택된 노트 데이터가 바뀐 사실을 UI에 다시 알립니다.</summary>
    internal void NotifySelectionChanged()
    {
        SelectionChanged?.Invoke(selectedNoteObjects);
    }

    /// <summary>
    /// Tab은 Tap의 손 방향 또는 Scratch의 Powered 상태를 전환합니다.
    /// Shift+Tab은 일반/Long 종류를 전환합니다.
    /// Knob는 Tab으로 다음 구간 Linear/Sin/Cos, Shift+Tab으로 Start/Middle을 전환합니다.
    /// </summary>
    public void EditSelectedNote(bool toggleLongType)
    {
        if (CanEditChart && placementController && selectedNoteObjects.Count == 0 &&
            placementController.CurrentTool == ChartToolType.Knob)
        {
            placementController.ToggleKnobMode(!toggleLongType);
            return;
        }
        if (!CanEditChart || !placementController ||
            selectedNoteObjects.Count == 0 ||
            !selectedNoteObjects[0])
        {
            return;
        }

        GameObject selectedObject = selectedNoteObjects[0];

        if (!ChartManager.TryGetNoteData(
                selectedObject,
                out ChartHolder holder,
                out int line,
                out NoteType noteType,
                out NoteHandleType handleType,
                out _) ||
            (noteType != NoteType.Knob && noteType != NoteType.Tap &&
             noteType != NoteType.LongTap &&
             noteType != NoteType.Scratch &&
             noteType != NoteType.LongScratch))
        {
            return;
        }

        bool succeeded;
        string error;

        if (noteType == NoteType.Knob)
        {
            ChartNotePointKind kind = !toggleLongType ? holder.knobPointKind :
                holder.knobPointKind == ChartNotePointKind.Start ? ChartNotePointKind.Mid : ChartNotePointKind.Start;
            ChartKnobInterpolation curve = !toggleLongType
                ? ChartPlacementController.NextKnobCurve(holder.knobCurve) : holder.knobCurve;
            succeeded = placementController.TryEditCenterNote(selectedObject, holder.AbsoluteChartPosition,
                kind, holder.knobX, out error, curve: !toggleLongType ? curve : null);
        }
        else if (noteType == NoteType.Scratch ||
            noteType == NoteType.LongScratch)
        {
            succeeded = toggleLongType
                ? placementController.TryToggleScratchLongNote(
                    selectedObject,
                    out error)
                : placementController.TryToggleScratchPowered(
                    selectedObject,
                    out error);
        }
        else if (toggleLongType)
        {
            succeeded = placementController.TryToggleTapLongNote(
                selectedObject,
                out error);
        }
        else
        {
            NoteHandleType targetHandle =
                handleType == NoteHandleType.Right
                    ? NoteHandleType.Left
                    : NoteHandleType.Right;
            succeeded = placementController.TryEditTapNote(
                selectedObject,
                holder.ChartNumber,
                holder.ChartPos,
                line,
                targetHandle,
                out error);
        }

        if (!succeeded)
        {
            Debug.LogWarning(error, this);
        }
    }

    /// <summary>
    /// 방향키 입력으로 선택된 노트의 라인 또는 채보 위치를 한 단계 이동합니다.
    /// </summary>
    public void MoveSelection(Vector2Int direction, bool moveByPage)
    {
        if (!CanEditChart || !placementController ||
            selectedNoteObjects.Count == 0 ||
            !selectedNoteObjects[0] ||
            Mathf.Abs(direction.x) + Mathf.Abs(direction.y) != 1)
        {
            return;
        }

        List<GameObject> groupNotes = GetSelectedNoteAnchors();
        if (groupNotes.Count > 1)
        {
            MoveSelectedGroup(groupNotes, direction, moveByPage);
            return;
        }

        GameObject selectedObject = selectedNoteObjects[0];

        if (!ChartManager.TryGetNoteData(
                selectedObject,
                out ChartHolder holder,
                out int sourceLine,
                out NoteType noteType,
                out NoteHandleType sourceHandle,
                out _))
        {
            return;
        }

        int targetLine = sourceLine;
        if (noteType.IsCenter())
        {
            int position = direction.y == 0 ? holder.AbsoluteChartPosition :
                GetMovedAbsolutePosition(holder.AbsoluteChartPosition, direction.y, moveByPage);
            double x = noteType == NoteType.Knob
                ? System.Math.Max(-1, System.Math.Min(1, holder.knobX + direction.x * 0.1)) : 0;
            placementController.TryEditCenterNote(selectedObject, position,
                noteType == NoteType.CenterHold ? holder.centerHoldPointKind : holder.knobPointKind,
                x, out string centerError);
            if (centerError != null) Debug.LogWarning(centerError, this);
            return;
        }
        int targetAbsolutePosition = holder.AbsoluteChartPosition;
        NoteHandleType targetHandle = sourceHandle;

        if (direction.x != 0)
        {
            if (!TryGetAdjacentLine(
                    noteType,
                    sourceLine,
                    direction.x,
                    out targetLine))
            {
                return;
            }

            targetHandle = targetLine switch
            {
                -1 => NoteHandleType.Left,
                -2 => NoteHandleType.Right,
                <= 2 => NoteHandleType.Left,
                _ => NoteHandleType.Right
            };
        }
        else
        {
            targetAbsolutePosition = GetMovedAbsolutePosition(
                targetAbsolutePosition,
                direction.y,
                moveByPage);

            if (targetAbsolutePosition == holder.AbsoluteChartPosition)
            {
                return;
            }
        }

        int targetMeasure =
            targetAbsolutePosition / ChartHolder.PositionUnitsPerMeasure;
        int targetPosition =
            targetAbsolutePosition % ChartHolder.PositionUnitsPerMeasure;
        bool moved;
        string error;

        switch (noteType)
        {
            case NoteType.Tap:
            case NoteType.LongTap:
                moved = placementController.TryEditTapNote(
                    selectedObject,
                    targetMeasure,
                    targetPosition,
                    targetLine,
                    targetHandle,
                    out error);
                break;
            case NoteType.Scratch:
            case NoteType.LongScratch:
                ScratchMotionData scratchMotion =
                    holder.GetScratchMotion(sourceLine);
                moved = placementController.TryEditScratchNote(
                    selectedObject,
                    targetMeasure,
                    targetPosition,
                    targetHandle,
                    holder.GetScratchPointType(sourceLine),
                    scratchMotion.MoveAmount,
                    scratchMotion.MotionType,
                    out error);
                break;
            case NoteType.Air:
                moved = placementController.TryEditAirNote(
                    selectedObject,
                    targetMeasure,
                    targetPosition,
                    targetLine,
                    holder.airNoteValues[sourceLine - 1],
                    out error);
                break;
            case NoteType.Speed:
                moved = placementController.TryEditSpeedNote(
                    selectedObject, targetMeasure, targetPosition,
                    holder.targetLineSpeed, out error);
                break;
            default:
                moved = false;
                error = $"{noteType} does not support keyboard movement.";
                break;
        }

        if (!moved)
        {
            Debug.LogWarning(
                error ??
                "The selected note could not be moved to the requested slot.",
                this);
        }
    }

    /// <summary>
    /// Up/Down shifts every selected note by the step of the first one;
    /// Left/Right shifts only main-line notes (Tap, Long Tap, Air) by one line.
    /// </summary>
    private void MoveSelectedGroup(List<GameObject> notes, Vector2Int direction, bool moveByPage)
    {
        int positionDelta = 0;
        if (direction.y != 0)
        {
            if (!ChartManager.TryGetNotePosition(notes[0], out int anchorPosition)) return;
            positionDelta = GetMovedAbsolutePosition(anchorPosition, direction.y, moveByPage) -
                anchorPosition;
            if (positionDelta == 0) return;
        }

        if (!placementController.TryMoveNotes(notes, positionDelta, direction.x, out string error))
        {
            Debug.LogWarning(error, this);
        }
    }

    private static bool TryGetAdjacentLine(
        NoteType noteType,
        int sourceLine,
        int direction,
        out int targetLine)
    {
        if (noteType.IsChartEvent())
        {
            targetLine = sourceLine;
            return false;
        }

        if (noteType.IsScratch())
        {
            targetLine = direction < 0 ? -1 : -2;
            return targetLine != sourceLine;
        }

        targetLine = sourceLine + direction;
        return targetLine >= 1 && targetLine <= ChartHolder.MainLineCount;
    }

    private static int GetMovedAbsolutePosition(
        int sourcePosition,
        int direction,
        bool moveByPage)
    {
        int maximumPosition = ChartHolder.MaximumAbsolutePosition;
        int targetPosition;

        if (moveByPage)
        {
            targetPosition = sourcePosition +
                direction * ChartHolder.PositionUnitsPerMeasure;
        }
        else if (ChartPlacementController.UseYClamp)
        {
            targetPosition = GetAdjacentGuidePosition(
                sourcePosition,
                direction);
        }
        else
        {
            targetPosition = sourcePosition + direction;
        }

        return targetPosition >= 0 && targetPosition <= maximumPosition
            ? targetPosition
            : sourcePosition;
    }

    /// <summary>현재 위치에서 입력 방향에 있는 가장 가까운 가이드 Pos를 찾습니다.</summary>
    private static int GetAdjacentGuidePosition(
        int sourcePosition,
        int direction)
    {
        int guideCount = Mathf.Max(1, ChartPlacementController.YGuideCount);
        int guideIndex = Mathf.RoundToInt(
            (float)sourcePosition * guideCount /
            ChartHolder.PositionUnitsPerMeasure);
        int maximumGuideIndex = MeasureCount * guideCount;

        while (guideIndex >= 0 && guideIndex <= maximumGuideIndex)
        {
            int guidePosition = GetGuidePosition(guideIndex, guideCount);

            if ((direction > 0 && guidePosition > sourcePosition) ||
                (direction < 0 && guidePosition < sourcePosition))
            {
                return guidePosition;
            }

            guideIndex += direction;
        }

        return sourcePosition;
    }

    private static int GetGuidePosition(int guideIndex, int guideCount)
    {
        return ChartHolder.GridIndexToAbsolutePosition(
            guideIndex,
            guideCount);
    }

    /// <summary>선택된 중앙·손 필드 노트 묶음을 채보 데이터와 함께 삭제합니다.</summary>
    public void DeleteSelection()
    {
        if (!CanEditChart || selectedNoteObjects.Count == 0)
        {
            return;
        }

        List<GameObject> groupNotes = GetSelectedNoteAnchors();
        if (groupNotes.Count > 1 && placementController)
        {
            placementController.TryDeleteNotes(groupNotes);
            ClearSelection();
            return;
        }

        GameObject selectedObject = selectedNoteObjects[0];

        if (!selectedObject)
        {
            ClearSelection();
            return;
        }

        if (!ChartManager.TryGetNotePosition(
                selectedObject,
                out int absolutePosition))
        {
            ClearSelection();
            return;
        }

        ChartEditHistory.ChartEditTransaction editTransaction =
            ChartEditHistory.BeginChange(absolutePosition);

        if (!ChartManager.DeleteNote(selectedObject))
        {
            return;
        }

        ChartEditHistory.CommitChange(editTransaction);
        placementController?.RefreshKnobPaths();
        ClearSelection();
    }

    private bool ClearSelectionVisuals()
    {
        if (selectedTargets.Count == 0 && selectedNoteObjects.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < selectedTargets.Count; i++)
        {
            if (selectedTargets[i])
            {
                selectedTargets[i].SetSelected(false);
            }
        }

        selectedTargets.Clear();
        selectedNoteObjects.Clear();
        return true;
    }

    private bool CanEditChart =>
        !placementController || placementController.CanEditChart;

    private void Select(ChartNoteSelectable clickedTarget)
    {
        ClearSelectionVisuals();
        AddTarget(clickedTarget);
        SelectionChanged?.Invoke(selectedNoteObjects);
    }

    /// <summary>
    /// Replaces the selection with every note whose anchor lies inside the
    /// rectangle, given in the local space of the field the drag started in.
    /// </summary>
    internal void SelectInFieldRect(Vector2 cornerA, Vector2 cornerB,
        bool? positionCorrection, bool useSpecialField)
    {
        if (!enabled || !CanEditChart) return;

        Transform field = useSpecialField ? specialNoteField : GetNoteField(positionCorrection);
        Rect area = Rect.MinMaxRect(Mathf.Min(cornerA.x, cornerB.x), Mathf.Min(cornerA.y, cornerB.y),
            Mathf.Max(cornerA.x, cornerB.x), Mathf.Max(cornerA.y, cornerB.y));
        ClearSelectionVisuals();
        foreach (ChartNoteSelectable target in field.GetComponentsInChildren<ChartNoteSelectable>())
        {
            // Views pending destruction or not attached to chart data are not notes.
            if (GetSelectionRank(target.NoteType) < 0 ||
                !ChartManager.TryGetNotePosition(target.gameObject, out _)) continue;
            if (area.Contains((Vector2)field.InverseTransformPoint(target.transform.position)))
                AddTarget(target);
        }
        SelectionChanged?.Invoke(selectedNoteObjects);
    }

    /// <summary>One view per distinct chart note, so linked copies count once.</summary>
    internal List<GameObject> GetSelectedNoteAnchors()
    {
        var anchors = new List<GameObject>();
        var keys = new List<(ChartHolder Holder, int Line, NoteType Type)>();
        foreach (GameObject view in selectedNoteObjects)
        {
            if (!view || !ChartManager.TryGetNoteData(view, out ChartHolder holder, out int line,
                    out NoteType type, out _, out _)) continue;
            var key = (holder, type.IsChartEvent() || type.IsCenter() ? 0 : line, type);
            if (keys.Contains(key)) continue;
            keys.Add(key);
            anchors.Add(view);
        }
        return anchors;
    }

    internal void ShowSelectionBox(Vector2 cornerA, Vector2 cornerB,
        bool? positionCorrection, bool useSpecialField)
    {
        Transform field = useSpecialField ? specialNoteField : GetNoteField(positionCorrection);
        if (!selectionBox)
        {
            var texture = Texture2D.whiteTexture;
            selectionBoxSprite = Sprite.Create(texture,
                new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            selectionBox = new GameObject("Selection Box").AddComponent<SpriteRenderer>();
            selectionBox.sprite = selectionBoxSprite;
            selectionBox.color = new Color(1f, 0.72f, 0.12f, 0.25f);
            selectionBox.sortingOrder = short.MaxValue;
        }

        if (selectionBox.transform.parent != field)
        {
            selectionBox.transform.SetParent(field, false);
            selectionBox.gameObject.layer = field.gameObject.layer;
        }
        selectionBox.transform.localPosition = (Vector3)((cornerA + cornerB) * 0.5f);
        selectionBox.transform.localRotation = Quaternion.identity;
        selectionBox.transform.localScale = new Vector3(
            Mathf.Abs(cornerB.x - cornerA.x), Mathf.Abs(cornerB.y - cornerA.y), 1f);
        selectionBox.gameObject.SetActive(true);
    }

    internal void HideSelectionBox()
    {
        if (selectionBox) selectionBox.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (selectionBox) DestroyOwned(selectionBox.gameObject);
        if (selectionBoxSprite) DestroyOwned(selectionBoxSprite);
    }

    private static void DestroyOwned(UnityEngine.Object target)
    {
        if (Application.isPlaying) Destroy(target);
        else DestroyImmediate(target);
    }

    private void AddTarget(ChartNoteSelectable clickedTarget)
    {
        GameObject[] linkedObjects = clickedTarget.LinkedNoteObjects;
        if (linkedObjects == null || linkedObjects.Length == 0)
        {
            AddSelectedObject(clickedTarget.gameObject);
        }
        else
        {
            if (clickedTarget.NoteType == NoteType.Camera)
                AddSelectedObject(clickedTarget.gameObject);
            for (int i = 0; i < linkedObjects.Length; i++)
            {
                AddSelectedObject(linkedObjects[i]);
            }
        }
    }

    /// <summary>새로 생성된 노트 뷰를 현재 선택으로 교체합니다.</summary>
    internal void SelectNoteObject(GameObject noteObject)
    {
        if (noteObject &&
            noteObject.TryGetComponent(
                out ChartNoteSelectable selectable))
        {
            Select(selectable);
        }
    }

    private void AddSelectedObject(GameObject noteObject)
    {
        if (!noteObject || selectedNoteObjects.Contains(noteObject))
        {
            return;
        }

        selectedNoteObjects.Add(noteObject);

        if (noteObject.TryGetComponent(
                out ChartNoteSelectable selectable))
        {
            selectable.SetSelected(true);
            selectedTargets.Add(selectable);
        }
    }

    private Transform GetNoteField(bool? positionCorrection)
    {
        return positionCorrection switch
        {
            false => leftNoteField,
            true => rightNoteField,
            null => middleNoteField
        };
    }

    private readonly struct SelectionCandidate
    {
        public ChartNoteSelectable Target { get; }
        public int ClickPriority { get; }
        public int SortingLayerValue { get; }
        public int SortingOrder { get; }
        public float DistanceSqr { get; }

        public SelectionCandidate(
            ChartNoteSelectable target,
            int clickPriority,
            int sortingLayerValue,
            int sortingOrder,
            float distanceSqr)
        {
            Target = target;
            ClickPriority = clickPriority;
            SortingLayerValue = sortingLayerValue;
            SortingOrder = sortingOrder;
            DistanceSqr = distanceSqr;
        }
    }
}
