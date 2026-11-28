namespace Motif.Sketch;

/// <summary>
/// The Seam between a deep adapter and its Fitting, named for what it reaches, such as "Folder".
/// The app writes its own Seams; a Seam the platform provides, such as HttpMessageHandler, is reused
/// as it is, and names its fake: one written by hand, or one that comes from a package.
/// </summary>
public sealed record Seam(string Name, bool Platform = false, string? Fake = null, string? FakePackage = null);
