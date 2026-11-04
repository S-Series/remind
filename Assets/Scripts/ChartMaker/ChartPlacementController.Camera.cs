using System.Collections.Generic;
using REmind.Charting;
using REmind.Data;
using UnityEngine;

public sealed partial class ChartPlacementController
{
    private void PlaceCameraRange(ChartHolder holder, Vector3 position, GameObject prefab)
    {
        ChartHolder open = null;
        foreach (ChartHolder candidate in ChartManager.ChartHolders)
            if (candidate.isCameraMove && !candidate.cameraIsLegacyReference && candidate.cameraEndPosition < 0)
            { open = candidate; break; }
        if (open != null)
        {
            if (holder.AbsoluteChartPosition <= open.AbsoluteChartPosition)
            { Debug.LogWarning("Place Camera End after its Start.", this); return; }
            if (!ChartManager.ValidateCameraRangeEdit(open, open.AbsoluteChartPosition,
                    holder.AbsoluteChartPosition, false, open.cameraOffsetX, open.cameraSpinDirection, out string error))
            { Debug.LogWarning(error, this); return; }
            var transaction = ChartEditHistory.BeginChange(open.AbsoluteChartPosition);
            open.cameraEndPosition = holder.AbsoluteChartPosition;
            ChartManager.NotifyChartChanged();
            ChartEditHistory.CommitChange(transaction);
            return;
        }
        if (holder.isCameraMove) return;
        var change = ChartEditHistory.BeginChange(holder.AbsoluteChartPosition);
        GameObject[] objects = CreateNoteObjects(prefab, position, NoteHandleType.Left, NoteType.Camera);
        if (!holder.AddCameraNote(objects)) { DestroyNoteObjects(objects); return; }
        Debug.Log("Camera Start placed. Click a later position to place its End.", this);
        ChartManager.NotifyChartChanged();
        ChartEditHistory.CommitChange(change);
    }

    private void RefreshCameraEndViews()
    {
        foreach (ChartHolder holder in ChartManager.ChartHolders)
        {
            GameObject[] objects = holder.cameraNoteObjects;
            if (!holder.isCameraMove || objects == null || objects.Length == 0) continue;
            bool finite = !holder.cameraIsLegacyReference && holder.cameraEndPosition >= 0;
            if (finite && objects.Length == 1 && objects[0])
            {
                GameObject end = Instantiate(GetMakingNotePrefab(NoteType.Camera) ?? objects[0], specialNoteField, false);
                end.name = "Camera End";
                holder.cameraNoteObjects = objects = new[] { objects[0], end };
                InitializeSelectionTargets(objects, NoteType.Camera);
            }
            if (!finite && objects.Length > 1)
            {
                objects[1].SetActive(false);
                Destroy(objects[1]);
                holder.cameraNoteObjects = objects = new[] { objects[0] };
                InitializeSelectionTargets(objects, NoteType.Camera);
            }
            if (objects[0]) objects[0].transform.localPosition = new Vector3(0, holder.WorldY, 0);
            if (finite && objects.Length > 1 && objects[1])
                objects[1].transform.localPosition = new Vector3(0,
                    ChartHolder.AbsolutePositionToWorldY(holder.cameraEndPosition), 0);
        }
    }
}
