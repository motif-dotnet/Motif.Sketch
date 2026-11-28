namespace Motif.Sketch;

/// <summary>
/// Core is Domain and UseCases; App is a runnable User port adapter at the top level; Adapters is one
/// project per port under Adapters/; Fakes and Specs sit under Checks/.
/// </summary>
public enum ProjectRole { Domain, UseCases, App, Adapters, Fakes, Specs }

/// <summary>A project. <see cref="Folder"/> is relative to the solution; its first part, if any, is the solution folder.</summary>
public sealed record PlannedProject(
    string Name,
    string Folder,
    string Template,
    string Namespace,
    ProjectRole Role,
    IReadOnlyList<string> References,
    IReadOnlyList<string> Packages)
{
    public string? SolutionFolder => Folder.Contains('/') ? Folder[..Folder.IndexOf('/')] : null;
}

/// <summary>A port. <see cref="Folder"/> is where its interface files go in UseCases ("" for the top level).</summary>
public sealed record PlannedPort(
    string Name,
    string? Description,
    Side Side,
    bool IsUser,
    IReadOnlyList<string> Interfaces,
    string Folder,
    IReadOnlyList<PlannedAdapter> Adapters);

/// <summary>
/// An adapter. <see cref="Class"/> is null for driving adapters, which keep their template's files.
/// <see cref="Folder"/> is where its class file goes inside its project ("" for the top level).
/// <see cref="Seams"/> are the code names of the Seams its one constructor takes, in order.
/// </summary>
public sealed record PlannedAdapter(
    string Name,
    AdapterKind Kind,
    string? Technology,
    string? Description,
    string Project,
    string? Class,
    string Folder,
    string Source,
    bool AutoAdded,
    IReadOnlyList<string> Seams);

/// <summary>
/// The Seam that one or more deep adapters on a port reach the outside world through. The Seam and its
/// real Fitting go in the adapters' project; the fake Fitting goes in the fakes, in <see cref="FakeFolder"/>.
/// A <see cref="Platform"/> Seam is the platform's type, with no interface or real Fitting to write
/// (<see cref="RealFitting"/> is empty); its fake is written, or comes from <see cref="FakePackage"/>.
/// </summary>
public sealed record PlannedSeam(
    string Name,
    string Port,
    IReadOnlyList<string> Adapters,
    string Project,
    string RealFitting,
    string FakeFitting,
    string FakeFolder,
    bool Platform,
    string? FakePackage);

/// <summary>Everything the plan says, worked out from a project, before it's written as Markdown.</summary>
public sealed record SolutionPlan(
    string Solution,
    string Title,
    string SystemName,
    string? SystemDescription,
    string? SystemTechnology,
    IReadOnlyList<PlannedProject> Projects,
    IReadOnlyList<PlannedPort> Ports,
    IReadOnlyList<PlannedSeam> Seams,
    IReadOnlyList<Element> NotPlaced,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<string> Problems)
{
    public PlannedProject Project(ProjectRole role) => Projects.First(p => p.Role == role);

    /// <summary>The application class name: the root without its dots, plus "Application".</summary>
    public string ApplicationClass => Solution.Replace(".", "") + "Application";
}
