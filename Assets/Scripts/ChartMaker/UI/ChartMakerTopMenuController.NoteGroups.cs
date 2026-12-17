using UnityEngine.UIElements;

// Edit menu section for extra note groups: pick the group to edit, add one,
// delete one, and set whether it starts hidden in the Game.
public sealed partial class ChartMakerTopMenuController
{
    private const string NoteGroupSectionName = "note-group-section";
    private const string DefaultGroupLabel = "Default";
    private VisualElement noteGroupSection;
    private string pendingNoteGroupName = "";

    private void BindNoteGroupMenu()
    {
        noteGroupSection = editMenuPopup.Q<VisualElement>(NoteGroupSectionName);
        if (noteGroupSection == null)
        {
            noteGroupSection = new VisualElement { name = NoteGroupSectionName };
            editMenuPopup.Add(noteGroupSection);
        }
        ChartExtraGroupState.Changed -= QueueNoteGroupMenuRebuild;
        ChartExtraGroupState.Changed += QueueNoteGroupMenuRebuild;
        RebuildNoteGroupMenu();
    }

    // The change can come from a button of this section, so rebuild after its click has finished.
    private void QueueNoteGroupMenuRebuild() =>
        noteGroupSection?.schedule.Execute(RebuildNoteGroupMenu);

    private void RebuildNoteGroupMenu()
    {
        if (noteGroupSection == null) return;
        noteGroupSection.Clear();
        string active = ChartExtraGroupState.ActiveGroup;
        noteGroupSection.Add(new Label("Note group: " + (active ?? DefaultGroupLabel)));
        AddNoteGroupButton((active == null ? "> " : "") + "Edit " + DefaultGroupLabel,
            () => SelectNoteGroup(null));
        foreach (ChartExtraGroupState.Group group in ChartExtraGroupState.Groups)
        {
            string name = group.Name;
            AddNoteGroupButton((active == name ? "> " : "") + "Edit " + name +
                (group.StartsHidden ? " (starts hidden)" : ""), () => SelectNoteGroup(name));
        }

        var nameField = new TextField("New group") { value = pendingNoteGroupName };
        nameField.RegisterValueChangedCallback(change => pendingNoteGroupName = change.newValue);
        noteGroupSection.Add(nameField);
        AddNoteGroupButton("Add Group", AddNoteGroup);
        if (active == null) return;
        bool hidden = false;
        foreach (ChartExtraGroupState.Group group in ChartExtraGroupState.Groups)
            if (group.Name == active) hidden = group.StartsHidden;
        AddNoteGroupButton(hidden ? "Show " + active + " From The Start"
            : "Hide " + active + " At The Start", () => ToggleNoteGroupHidden(active, !hidden));
        AddNoteGroupButton("Delete Group " + active + " (no undo)", () => DeleteNoteGroup(active));
    }

    private void AddNoteGroupButton(string label, System.Action clicked)
    {
        var button = new Button(clicked) { text = label };
        button.AddToClassList("menu-item");
        noteGroupSection.Add(button);
    }

    private void SelectNoteGroup(string name)
    {
        HideMenus();
        if (!TryRequireDocumentEditing("change the note group")) return;
        ChartExtraGroupState.SetActive(name);
        SetStatus("Editing note group: " + (name ?? DefaultGroupLabel) + ".", false);
    }

    private void AddNoteGroup()
    {
        if (!TryRequireDocumentEditing("add a note group")) return;
        if (!ChartExtraGroupState.TryCreate(pendingNoteGroupName, out string error))
        {
            SetStatus(error, true);
            return;
        }
        string created = ChartExtraGroupState.ActiveGroup;
        pendingNoteGroupName = "";
        HideMenus();
        SetStatus("Added note group " + created + ". New notes join it.", false);
    }

    private void ToggleNoteGroupHidden(string name, bool startsHidden)
    {
        HideMenus();
        if (!TryRequireDocumentEditing("change a note group")) return;
        ChartExtraGroupState.SetStartsHidden(name, startsHidden);
        SetStatus("Note group " + name + (startsHidden
            ? " starts hidden; the song script shows it."
            : " is shown from the start."), false);
    }

    private void DeleteNoteGroup(string name)
    {
        HideMenus();
        if (!TryRequireDocumentEditing("delete a note group")) return;
        selectionController?.ClearSelection();
        ChartManager.RemoveLayerNotes(name);
        ChartExtraGroupState.Remove(name);
        // An undo could bring back notes of a group that no longer exists.
        ChartEditHistory.Clear();
        SetStatus("Deleted note group " + name + " and its notes.", false);
    }
}
