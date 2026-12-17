using REmind.Data;
using UnityEngine;

public partial class ChartHolder
{
    // Extra note group each lane note belongs to; null is the chart's own notes.
    // 0-3: main lines 1-4, 4-5: left/right scratch lines.
    public string[] noteLayers;
    // Same, for the Air notes of main lines 1-4.
    public string[] airLayers;

    /// <summary>Group of the lane note in this storage slot; null for the chart's own note or an empty slot.</summary>
    public string GetNoteLayer(int storageIndex)
    {
        EnsureStorage();
        return noteTypes[storageIndex] != NoteType.Unknown ? noteLayers[storageIndex] : null;
    }

    public string GetAirLayer(int index)
    {
        EnsureStorage();
        return airNoteValues[index] > 0 ? airLayers[index] : null;
    }

    /// <summary>
    /// Finds which group the note shown by this object belongs to. Everything
    /// that is not a lane or Air note belongs to the chart itself (null).
    /// </summary>
    internal bool TryGetLayerOfObject(GameObject noteObject, out string layer)
    {
        layer = null;
        if (!ContainsNoteObject(noteObject)) return false;
        int index = FindNoteGroup(tapNoteObjectGroups, noteObject);
        if (index >= 0) { layer = GetNoteLayer(index); return true; }
        index = FindNoteGroup(scratchNoteObjectGroups, noteObject);
        if (index >= 0) { layer = GetNoteLayer(MainLineCount + index); return true; }
        index = FindNoteGroup(airNoteObjectGroups, noteObject);
        if (index >= 0) layer = GetAirLayer(index);
        return true;
    }

    /// <summary>True when the object shows a note outside the group being edited.</summary>
    public bool IsOutsideActiveLayer(GameObject noteObject) =>
        TryGetLayerOfObject(noteObject, out string layer) &&
        layer != ChartExtraGroupState.ActiveGroup;
}
