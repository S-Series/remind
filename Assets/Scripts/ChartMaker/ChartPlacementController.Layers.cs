using System.Collections.Generic;
using UnityEngine;

public partial class ChartPlacementController
{
    private void HandleNoteGroupChanged()
    {
        if (selectionController) selectionController.ClearSelection();
        ChartExtraGroupState.AlignLongNotes(ChartManager.ChartHolders);
        RefreshLayerLocks();
    }

    /// <summary>
    /// Fades every note outside the group being edited and keeps it from
    /// being selected. It still takes up its place for the placement rules.
    /// </summary>
    public void RefreshLayerLocks()
    {
        string active = ChartExtraGroupState.ActiveGroup;
        bool editingGroup = active != null;
        IReadOnlyList<ChartHolder> holders = ChartManager.ChartHolders;
        for (int h = 0; h < holders.Count; h++)
        {
            ChartHolder holder = holders[h];
            holder.EnsureStorage();
            for (int i = 0; i < ChartHolder.MainLineCount; i++)
            {
                SetLocked(holder.tapNoteObjectGroups[i], holder.GetNoteLayer(i) != active);
                SetLocked(holder.airNoteObjectGroups[i], holder.GetAirLayer(i) != active);
            }
            for (int i = 0; i < ChartHolder.ScratchLineCount; i++)
                SetLocked(holder.scratchNoteObjectGroups[i],
                    holder.GetNoteLayer(ChartHolder.MainLineCount + i) != active);
            // Everything else belongs to the chart itself.
            SetLocked(holder.speedNoteObjects, editingGroup);
            SetLocked(holder.effectNoteObjects, editingGroup);
            SetLocked(holder.cameraNoteObjects, editingGroup);
            SetLocked(holder.markerNoteObjects, editingGroup);
            SetLocked(holder.centerTapObjects, editingGroup);
            SetLocked(holder.centerHoldObjects, editingGroup);
            SetLocked(holder.knobPointObjects, editingGroup);
            SetLocked(holder.secondKnobPoint?.knobPointObjects, editingGroup);
        }
    }

    private static void SetLocked(GameObject[] noteObjects, bool locked)
    {
        if (noteObjects == null) return;
        foreach (GameObject noteObject in noteObjects)
            if (noteObject && noteObject.TryGetComponent(out ChartNoteSelectable selectable))
                selectable.SetLocked(locked);
    }
}
