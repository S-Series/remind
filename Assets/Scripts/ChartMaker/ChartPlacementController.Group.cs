using System.Collections.Generic;
using REmind.Data;
using UnityEngine;

/// <summary>
/// Box selection and the edits that apply to several selected notes at once.
/// A group edit is one Undo step; if any note cannot move, every touched
/// position is restored so the chart never keeps a half-applied move.
/// </summary>
public sealed partial class ChartPlacementController
{
    private bool isBoxSelecting;
    private Vector2 boxStartLocal;
    private bool? boxPositionCorrection;
    private bool boxUsesSpecialField;

    private bool isGroupDragging;
    private List<GameObject> groupDragNotes;
    private GameObject groupDragAnchor;
    private int groupDragSourcePosition;
    private int groupDragPositionDelta;

    /// <summary>
    /// Shifts every given note by the same time delta. The line delta applies
    /// only to main-line notes (Tap, Long Tap, Air); other notes keep their lane.
    /// </summary>
    internal bool TryMoveNotes(IReadOnlyList<GameObject> notes, int positionDelta,
        int lineDelta, out string error)
    {
        if (!TryRequireEditingAvailable(out error)) return false;

        var moves = new List<GroupMove>();
        var positions = new List<int>();
        foreach (GameObject note in notes)
        {
            if (!ChartManager.TryGetNoteData(note, out ChartHolder holder, out int line,
                    out NoteType type, out NoteHandleType handle, out _))
            {
                error = "A selected note could not be found.";
                return false;
            }

            int source = holder.AbsoluteChartPosition;
            int target = source + positionDelta;
            if (target < 0 || target > ChartHolder.MaximumAbsolutePosition)
            {
                error = "The selection would move outside the chart.";
                return false;
            }

            int targetLine = line;
            NoteHandleType targetHandle = handle;
            if (lineDelta != 0 && type is NoteType.Tap or NoteType.LongTap or NoteType.Air)
            {
                targetLine = line + lineDelta;
                if (targetLine < 1 || targetLine > ChartHolder.MainLineCount)
                {
                    error = "The selection would move outside lines 1-4.";
                    return false;
                }
                targetHandle = targetLine <= 2 ? NoteHandleType.Left : NoteHandleType.Right;
            }

            if (target == source && targetLine == line) continue;
            moves.Add(new GroupMove(note, type, source, line, target, targetLine, targetHandle));
            positions.Add(source);
            positions.Add(target);
        }

        if (moves.Count == 0)
        {
            error = null;
            return true;
        }

        // Every note shifts by the same vector, so moving the leading notes first
        // frees the slots the trailing notes move into.
        moves.Sort((a, b) =>
        {
            if (positionDelta != 0 && a.Source != b.Source)
                return positionDelta > 0 ? b.Source.CompareTo(a.Source) : a.Source.CompareTo(b.Source);
            return lineDelta >= 0 ? b.Line.CompareTo(a.Line) : a.Line.CompareTo(b.Line);
        });

        ChartNoteSelectionController.SelectedNote[] selectionBefore =
            selectionController ? selectionController.CaptureSelection() : null;
        ChartEditHistory.ChartEditTransaction transaction =
            ChartEditHistory.BeginChange(positions.ToArray());
        foreach (GroupMove move in moves)
        {
            if (!TryApplyGroupMove(move, out string moveError))
            {
                ChartEditHistory.RevertChange(transaction, this);
                if (selectionBefore != null) selectionController.RestoreSelection(selectionBefore);
                error = $"{move.Type} at {move.Source} could not move to {move.Target}: " +
                    (moveError ?? "the target slot is not available.") + " Nothing was moved.";
                return false;
            }
        }

        ChartEditHistory.CommitChange(transaction);
        RefreshGroupViews(positions);
        error = null;
        return true;
    }

    /// <summary>Deletes every given note as one Undo step.</summary>
    internal bool TryDeleteNotes(IReadOnlyList<GameObject> notes)
    {
        if (!CanEditChart) return false;

        var positions = new List<int>();
        foreach (GameObject note in notes)
            if (ChartManager.TryGetNotePosition(note, out int position)) positions.Add(position);
        if (positions.Count == 0) return false;

        ChartEditHistory.ChartEditTransaction transaction =
            ChartEditHistory.BeginChange(positions.ToArray());
        bool deleted = false;
        foreach (GameObject note in notes)
            if (note && ChartManager.DeleteNote(note)) deleted = true;
        if (!deleted) return false;

        ChartEditHistory.CommitChange(transaction);
        RefreshKnobPaths();
        RefreshCameraEndViews();
        return true;
    }

    private static bool TryApplyGroupMove(GroupMove move, out string error)
    {
        // Earlier moves in the same group can reshape shared rows, so read the
        // note's current data instead of the values captured while planning.
        if (!ChartManager.TryGetNoteData(move.Note, out ChartHolder holder, out _,
                out NoteType type, out _, out _))
        {
            error = "The note disappeared during the move.";
            return false;
        }

        if (type.IsCenter())
        {
            return ChartManager.EditCenterNote(move.Note, move.Target,
                type == NoteType.CenterHold ? holder.centerHoldPointKind : holder.knobPointKind,
                type == NoteType.Knob ? holder.knobX : 0d, out error);
        }

        error = null;
        return ChartManager.MoveNote(move.Note, move.Target, move.TargetLine, move.TargetHandle);
    }

    /// <summary>
    /// Recreates the views of the touched rows from their data, the same path
    /// Undo uses, then selects the moved notes again.
    /// </summary>
    private void RefreshGroupViews(List<int> positions)
    {
        ChartNoteSelectionController.SelectedNote[] selection =
            selectionController ? selectionController.CaptureSelection() : null;
        foreach (int position in new HashSet<int>(positions))
        {
            ChartHolder holder = ChartManager.GetHolder(position);
            if (holder != null) ChartManager.RestoreHolder(position, holder.CloneData());
        }

        RebuildChartViews();
        if (selection != null) selectionController.RestoreSelection(selection);
    }

    /// <summary>Starts a box selection or a group drag; false lets the single-note drag run.</summary>
    private bool TryBeginMultiDrag(ChartAction source, Vector2 normalizedPosition,
        bool? positionCorrection)
    {
        if (!selectionController) return false;

        bool special = source && source.IsSpecialField;
        if (selectionController.FindSelectedNoteAt(normalizedPosition, positionCorrection, special) is
                { } pressed && selectionController.GetSelectedNoteAnchors() is { Count: > 1 } notes)
        {
            BeginGroupDrag(pressed.gameObject, notes, normalizedPosition, positionCorrection);
            return true;
        }

        if (selectionController.HasNoteAt(normalizedPosition, positionCorrection, special))
            return false;

        selectionController.ClearSelection();
        isBoxSelecting = true;
        boxPositionCorrection = positionCorrection;
        boxUsesSpecialField = special;
        boxStartLocal = NormalizedToNoteFieldPosition(normalizedPosition);
        UpdateBoxSelection(normalizedPosition);
        return true;
    }

    private void UpdateBoxSelection(Vector2 normalizedPosition)
    {
        selectionController.ShowSelectionBox(boxStartLocal,
            NormalizedToNoteFieldPosition(normalizedPosition),
            boxPositionCorrection, boxUsesSpecialField);
    }

    private void FinishBoxSelection(Vector2 normalizedPosition)
    {
        isBoxSelecting = false;
        selectionController.HideSelectionBox();
        selectionController.SelectInFieldRect(boxStartLocal,
            NormalizedToNoteFieldPosition(normalizedPosition),
            boxPositionCorrection, boxUsesSpecialField);
    }

    private void CancelBoxSelection()
    {
        if (!isBoxSelecting) return;
        isBoxSelecting = false;
        if (selectionController) selectionController.HideSelectionBox();
    }

    private void BeginGroupDrag(GameObject anchor, List<GameObject> notes,
        Vector2 normalizedPosition, bool? positionCorrection)
    {
        if (!ChartManager.TryGetNotePosition(anchor, out groupDragSourcePosition)) return;
        groupDragAnchor = anchor;
        groupDragNotes = notes;
        groupDragPositionDelta = 0;
        CaptureDragTransforms(selectionController.SelectedNoteObjects);
        isGroupDragging = true;
        RefreshPreviewVisibility();
        UpdateGroupDrag(normalizedPosition, positionCorrection);
    }

    /// <summary>Group drags move along time only; lanes stay as they are.</summary>
    private void UpdateGroupDrag(Vector2 normalizedPosition, bool? positionCorrection)
    {
        ChartManager.TryGetNoteData(groupDragAnchor, out _, out _, out NoteType anchorType,
            out _, out _);
        GetNotePlacement(normalizedPosition, anchorType, positionCorrection,
            out Vector3 target, out _, out _);
        groupDragPositionDelta =
            ChartHolder.WorldYToAbsolutePosition(target.y) - groupDragSourcePosition;
        float offsetY = ChartHolder.PositionDeltaToWorldLength(groupDragPositionDelta);
        for (int i = 0; i < dragObjects.Length; i++)
        {
            if (!dragObjects[i]) continue;
            dragObjects[i].transform.localPosition = dragOriginalPositions[i] + Vector3.up * offsetY;
        }
    }

    private void CommitGroupDrag()
    {
        int delta = groupDragPositionDelta;
        List<GameObject> notes = groupDragNotes;
        RestoreDragTransforms();
        FinishGroupDrag();
        if (delta != 0 && !TryMoveNotes(notes, delta, 0, out string error))
            Debug.LogWarning(error, this);
    }

    private void CancelGroupDrag()
    {
        if (!isGroupDragging) return;
        RestoreDragTransforms();
        FinishGroupDrag();
    }

    private void FinishGroupDrag()
    {
        isGroupDragging = false;
        groupDragNotes = null;
        groupDragAnchor = null;
        groupDragPositionDelta = 0;
        dragObjects = null;
        dragOriginalParents = null;
        dragOriginalPositions = null;
        RefreshPreviewVisibility();
    }

    private readonly struct GroupMove
    {
        public readonly GameObject Note;
        public readonly NoteType Type;
        public readonly int Source, Line, Target, TargetLine;
        public readonly NoteHandleType TargetHandle;

        public GroupMove(GameObject note, NoteType type, int source, int line,
            int target, int targetLine, NoteHandleType targetHandle)
        {
            Note = note;
            Type = type;
            Source = source;
            Line = line;
            Target = target;
            TargetLine = targetLine;
            TargetHandle = targetHandle;
        }
    }
}
