namespace Motif.Sketch;

/// <summary>What happened when a task touched the outside world.</summary>
/// <param name="Title">What to tell the user: that it worked, or what couldn't be done.</param>
public sealed record Outcome(
    string Title, bool Succeeded, bool Cancelled, IReadOnlyList<string> Problems, IReadOnlyList<string> Warnings)
{
    public static Outcome Ok(string title, IReadOnlyList<string>? warnings = null) =>
        new(title, true, false, [], warnings ?? []);
    public static Outcome WasCancelled { get; } = new("Cancelled", false, true, [], []);
    public static Outcome Failed(string title, IReadOnlyList<string> problems) =>
        new(title, false, false, problems, []);
    public static Outcome Failed(string title, string problem) => new(title, false, false, [problem], []);
}

/// <summary>How the app came up.</summary>
public enum StartedAs
{
    /// <summary>A blank project: no autosave and no link.</summary>
    Fresh,
    /// <summary>Work restored from autosave.</summary>
    Restored,
    /// <summary>A shared snapshot, read-only.</summary>
    Snapshot,
    /// <summary>The app is open in another tab, which owns autosave; this tab is read-only.</summary>
    OtherTab,
    /// <summary>The bundled example, read-only like a snapshot: from an <c>#example</c> link, or instead of empty work.</summary>
    Example,
    /// <summary>A public GitHub repo's sketch, from a <c>#repo=owner/name</c> link: read-only like a snapshot.</summary>
    Repo,
}

/// <summary>What to tell the user when a task finishes, or <see cref="None"/> when there's nothing to say.</summary>
/// <param name="Text">A line more, or empty.</param>
public sealed record Note(string Title, string Text)
{
    public static readonly Note None = new("", "");
}

/// <param name="Problem">Why a link couldn't be opened, if one was given and was bad, or <see cref="Note.None"/>.</param>
/// <param name="Note">What else to tell the user about how the app came up, such as that another tab owns it, or <see cref="Note.None"/>.</param>
public sealed record StartResult(StartedAs StartedAs, Note Problem, Note Note)
{
    public StartResult(StartedAs startedAs) : this(startedAs, Note.None, Note.None)
    {
    }
}

/// <summary>What Export glossary did.</summary>
/// <param name="Added">The terms added, alphabetically. Empty on success means the glossary already had them all and wasn't written.</param>
/// <param name="AlreadyThere">How many of the sketch's terms the glossary already had.</param>
/// <param name="FileName">The glossary file read or written.</param>
/// <param name="Title">What to tell the user: what was written, or that it couldn't be.</param>
/// <param name="Text">The terms added, or why it couldn't be done.</param>
public sealed record GlossaryOutcome(
    bool Succeeded, bool Cancelled, IReadOnlyList<string> Added, int AlreadyThere, string? FileName,
    string Title, string Text)
{
    public static GlossaryOutcome WasCancelled { get; } = new(false, true, [], 0, null, "Cancelled", "");
    public static GlossaryOutcome Failed(string problem) =>
        new(false, false, [], 0, null, "The glossary couldn't be exported", problem);
}

/// <summary>What Copy link did.</summary>
/// <param name="Link">The link, to show for copying by hand when the clipboard failed.</param>
/// <param name="IsLong">Long enough that some chat and email tools may cut it.</param>
/// <param name="Title">What to tell the user.</param>
/// <param name="Text">A line more: why a long link may be cut, or why it couldn't be copied.</param>
public sealed record LinkOutcome(bool Succeeded, string Link, bool IsLong, string Title, string Text);

/// <summary>The User port's command half: everything the user can do.</summary>
/// <remarks>
/// Every editing task is one undo step and throws <see cref="ProjectRuleException"/> (leaving the
/// project untouched) if it would break a rule. Ids are those shown by <see cref="ForSeeing"/>.
/// </remarks>
public interface ForDoing
{
    /// <summary>
    /// Starts the app: the example for an <c>#example</c> link, a public repo's sketch for a
    /// <c>#repo=owner/name</c> link, a snapshot link if the fragment holds one,
    /// else the autosaved work, else a blank project. With <paramref name="exampleIfEmpty"/> (a phone, which
    /// can't edit), the example is shown read-only instead of a blank or empty project.
    /// </summary>
    Task<StartResult> Start(string? fragment, bool exampleIfEmpty = false);

    Task NewProject();
    Task<Outcome> Open();
    Task<Outcome> Save();
    Task<Outcome> SaveAs();
    Task<Note> OpenExample();

    /// <summary>Turns a shared snapshot into the visitor's own work, replacing their autosave.</summary>
    Task<Note> MakeCopyToEdit();

    /// <summary>Takes autosave over from the tab that owns it, and carries on with the latest work here.</summary>
    Task<Note> UseThisTab();

    Task<Outcome> ExportContextDiagram();
    Task<Outcome> ExportSketch();
    Task<Outcome> ExportPlan();

    /// <summary>
    /// Writes glossary entries for the sketch's actors, external systems, storage and ports. With
    /// <paramref name="intoExisting"/> it asks for the project's glossary and adds only the terms it doesn't
    /// have yet (by Sketch id, or by name), leaving everything people wrote as it was; otherwise it writes a
    /// new glossary.md. Works read-only too, like the other exports.
    /// </summary>
    Task<GlossaryOutcome> ExportGlossary(bool intoExisting);
    Task<LinkOutcome> CopyLink(string pageUrl);

    void RenameProject(string title);

    // Context diagram
    string AddElement(ElementType type);
    void RenameElement(string elementId, string name);
    void DescribeElement(string elementId, string? description);
    void SetElementTechnology(string elementId, string? technology);
    void SetCodeRoot(string? codeRoot);
    void SetElementType(string elementId, ElementType type);
    void DeleteElement(string elementId);
    void MoveElement(string elementId, double x, double y);
    void SetRelationshipLabel(string relationshipId, string? label);
    void SetRelationshipDirection(string relationshipId, RelationshipDirection direction);
    void AutoLayout();
    void AutoLayoutAll();

    // Sketch
    Note StartSketch();
    string AddPort(Side side);
    void RenamePort(string portId, string name);
    void DescribePort(string portId, string? description);
    void DeletePort(string portId);
    void MovePort(string portId, int indexOnSide);
    string Place(string elementId, string portId, int? index = null);
    string PlaceOnNewPort(string elementId, Side side);
    void MergeInto(string elementId, string adapterId);
    void RemoveSource(string adapterId, string elementId);
    string AddAdapter(string portId, AdapterKind kind = AdapterKind.Real);
    void MoveAdapter(string adapterId, string portId, int? index = null);
    void RemoveAdapter(string adapterId);
    void RenameAdapter(string adapterId, string name);
    void SetAdapterTechnology(string adapterId, string? technology);
    void DescribeAdapter(string adapterId, string? description);
    void SetAdapterKind(string adapterId, AdapterKind kind);
    void SetAdapterSeam(string adapterId, string? seam);
    void SetAdapterSeams(string adapterId, IReadOnlyList<Seam> seams);

    void Undo();
    void Redo();
}
