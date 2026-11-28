namespace Motif.Sketch.Specs;

/// <summary>
/// The plan for deep adapters, as Motif.NET's adapters design note sets out: adapters named
/// for their port then their way, and a Seam with a real and a fake Fitting in place of a port fake.
/// </summary>
public sealed class PlanningDeepAdapters
{
    /// <summary>The example with no Seams but the IndexedDB adapter's, which reaches the browser through one.</summary>
    private static async Task<Harness> WithDeepAutosave()
    {
        var h = await Harness.WithExample();
        h.ClearSeams();
        h.Tasks.SetAdapterSeams(h.Adapter("IndexedDB").Id, [new("Browser Storage")]);
        return h;
    }

    private static async Task<string> Plan(Harness h)
    {
        var outcome = await h.Tasks.ExportPlan();
        outcome.Problems.Should().BeEmpty();
        return h.PlanExports.Written.Single().Markdown;
    }

    [Fact]
    public void Adapters_are_named_for_their_port_then_their_way()
    {
        SolutionPlanner.ClassFor("ForCopying", "BrowserClipboard", null, AdapterKind.Real)
            .Should().Be("ForCopyingViaBrowserClipboard");
        SolutionPlanner.ClassFor("ForCopying", "ForCopying", "Clipboard API", AdapterKind.Real)
            .Should().Be("ForCopyingViaClipboardApi");
        SolutionPlanner.ClassFor("ForCopying", "ForCopyingViaBrowser", null, AdapterKind.Real)
            .Should().Be("ForCopyingViaBrowser");
        SolutionPlanner.ClassFor("ForCopying", "", null, AdapterKind.Simulated)
            .Should().Be("ForCopyingViaSimulated");
        SolutionPlanner.ClassFor("ForCopying", "", null, AdapterKind.Real).Should().BeNull();
    }

    [Fact]
    public void Fakes_keep_the_fake_first()
    {
        SolutionPlanner.ClassFor("ForCopying", "FakeForCopying", null, AdapterKind.Fake)
            .Should().Be("FakeForCopying");
        SolutionPlanner.ClassFor("Projects", "", null, AdapterKind.Fake).Should().Be("FakeProjects");
    }

    [Fact]
    public async Task A_deep_adapter_gets_its_Seam_with_a_real_and_a_fake_Fitting_in_place_of_a_port_fake()
    {
        var md = await Plan(await WithDeepAutosave());

        md.Should().Contain(
            "| For autosaving | IndexedDB | `BrowserStorage` | `JsInteropBrowserStorage` | `FakeBrowserStorage` (`ForAutosaving/`) |");
        md.Should().Contain("public sealed class ForAutosavingViaIndexedDB(BrowserStorage browserStorage) : ForAutosaving");
        md.Should().NotContain("FakeForAutosaving");
    }

    [Fact]
    public async Task A_port_with_an_adapter_that_is_its_own_Fitting_still_gets_a_port_fake()
    {
        var h = await WithDeepAutosave();
        h.Tasks.AddAdapter(h.Port("For autosaving").Id, AdapterKind.Simulated);

        var md = await Plan(h);

        md.Should().Contain("| For autosaving | Fake for autosaving | Fake | - | `Motif.Sketch.Fakes` (`ForAutosaving/`) | `FakeForAutosaving` | Added by the plan");
    }

    [Fact]
    public async Task A_drawn_port_fake_beside_deep_adapters_is_warned_about()
    {
        var h = await WithDeepAutosave();
        h.Tasks.AddAdapter(h.Port("For autosaving").Id, AdapterKind.Fake);

        var outcome = await h.Tasks.ExportPlan();

        outcome.Succeeded.Should().BeTrue();
        outcome.Warnings.Should().ContainSingle(w => w.Contains("Fake for autosaving"))
            .Which.Should().Contain("fake Fittings");
    }

    [Fact]
    public async Task The_fakes_and_specs_reference_the_adapter_projects_with_Seams()
    {
        var md = await Plan(await WithDeepAutosave());

        md.Should().Contain("| `Motif.Sketch.Fakes` | `Motif.Sketch.UseCases`, `Motif.Sketch.ForAutosaving` |");
        md.Should().Contain(
            "| `Motif.Sketch.Specs` | `Motif.Sketch.UseCases`, `Motif.Sketch.Fakes`, `Motif.Sketch.ForAutosaving` |");
    }

    [Fact]
    public async Task Without_Seams_the_fakes_and_specs_reference_no_adapter_projects()
    {
        var h = await Harness.WithExample();
        h.ClearSeams();

        var md = await Plan(h);

        md.Should().Contain("| `Motif.Sketch.Fakes` | `Motif.Sketch.UseCases` |");
        md.Should().NotContain("Fitting");
    }

    [Fact]
    public async Task A_ports_real_adapters_are_offered_in_the_order_drawn()
    {
        var h = await Harness.WithExample();
        var port = h.Port("For storing projects").Id;
        h.Tasks.RenameAdapter(h.Tasks.AddAdapter(port), "Download");

        var md = await Plan(h);

        md.Should().Contain("On For storing projects, the real adapters are offered in this order: Browser Files, then Download.");
    }

    [Fact]
    public async Task Two_adapters_on_a_port_can_share_a_Seam()
    {
        var h = await WithDeepAutosave();
        var other = h.Tasks.AddAdapter(h.Port("For autosaving").Id);
        h.Tasks.RenameAdapter(other, "Local Storage");
        h.Tasks.SetAdapterSeams(other, [new("Browser Storage")]);

        var md = await Plan(h);

        md.Should().Contain("| For autosaving | IndexedDB, Local Storage | `BrowserStorage` |");
    }

    [Theory]
    [InlineData("42", "usable code name")]
    [InlineData("For copying", "interface called 'ForCopying'")]
    [InlineData("For storing projects via browser files", "class called 'ForStoringProjectsViaBrowserFiles'")]
    public async Task A_Seam_that_cant_be_named_blocks_the_plan(string seam, string problem)
    {
        var h = await Harness.WithExample();
        h.Tasks.SetAdapterSeams(h.Adapter("IndexedDB").Id, [new(seam)]);

        var outcome = await h.Tasks.ExportPlan();

        outcome.Succeeded.Should().BeFalse();
        outcome.Problems.Should().Contain(p => p.Contains(problem));
    }

    [Fact]
    public async Task Ports_not_named_for_their_purpose_are_warned_about_in_one_line()
    {
        var h = await Harness.WithExample();
        h.Tasks.RenamePort(h.Port("For storing projects").Id, "Projects");
        h.Tasks.RenamePort(h.Port("For autosaving").Id, "Autosave");
        h.Tasks.RenamePort(h.Port("For copying").Id, "Clipboard");

        var outcome = await h.Tasks.ExportPlan();

        outcome.Succeeded.Should().BeTrue();
        outcome.Warnings.Should().ContainSingle(w => w.Contains("For …")).Which.Should()
            .Contain("Projects, Autosave and Clipboard")
            .And.NotContain("User");
    }

    [Fact]
    public async Task Ports_named_for_their_purpose_get_no_such_warning()
    {
        var h = await Harness.WithExample();

        var outcome = await h.Tasks.ExportPlan();

        outcome.Succeeded.Should().BeTrue();
        outcome.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task The_same_Seam_on_two_ports_blocks_the_plan()
    {
        var h = await WithDeepAutosave();
        h.Tasks.SetAdapterSeams(h.Adapter("SVG Files").Id, [new("Browser Storage")]);

        var outcome = await h.Tasks.ExportPlan();

        outcome.Problems.Should().Contain(p => p.Contains("'BrowserStorage'") && p.Contains("more than one port"));
    }

    private static readonly Seam GitHubHandler = new("HttpMessageHandler", Platform: true, Fake: "Fake GitHub");

    private static readonly Seam Clock =
        new("TimeProvider", Platform: true, Fake: "FakeTimeProvider",
            FakePackage: "Microsoft.Extensions.TimeProvider.Testing");

    /// <summary>The example with no Seams but these on its GitHub adapter, and no fake of its port.</summary>
    private static async Task<Harness> WithGitHubOver(params Seam[] seams)
    {
        var h = await Harness.WithExample();
        h.ClearSeams();
        var port = h.Port("For opening repos");
        foreach (var fake in port.Adapters.Where(a => a.Kind == AdapterKind.Fake).ToList())
            h.Tasks.RemoveAdapter(fake.Id);
        h.Tasks.SetAdapterSeams(h.Adapter("GitHub").Id, seams);
        return h;
    }

    [Fact]
    public async Task A_platform_Seam_gets_a_fake_Fitting_but_no_interface_or_real_Fitting()
    {
        var md = await Plan(await WithGitHubOver(GitHubHandler));

        md.Should().Contain(
            "| For opening repos | GitHub | `HttpMessageHandler` | The platform's | `FakeGitHub` (`ForOpeningRepos/`) |");
        md.Should().Contain("public sealed class FakeGitHub : HttpMessageHandler");
        md.Should().NotContain("interface HttpMessageHandler")
            .And.NotContain("FakeForOpeningRepos");
    }

    [Fact]
    public void A_platform_Seams_fake_is_named_for_the_Seam_unless_it_names_its_own()
    {
        SolutionPlanner.FakeFor(new Seam("HttpMessageHandler", Platform: true))
            .Should().Be("FakeHttpMessageHandler");
        SolutionPlanner.FakeFor(GitHubHandler).Should().Be("FakeGitHub");
        SolutionPlanner.FakeFor(new Seam("Browser Storage")).Should().Be("FakeBrowserStorage");
    }

    [Fact]
    public async Task A_fake_from_a_package_is_referenced_by_the_fakes_and_specs_and_isnt_written()
    {
        var md = await Plan(await WithGitHubOver(Clock));

        md.Should().Contain(
            "| For opening repos | GitHub | `TimeProvider` | The platform's | `FakeTimeProvider`, from `Microsoft.Extensions.TimeProvider.Testing` |");
        md.Should().Contain(
            "(`Checks/Motif.Sketch.Fakes/`): every fake Fitting, and every fake of a port whose adapters are their own Fittings, with a folder per port (")
            .And.Contain("Packages: `Microsoft.Extensions.TimeProvider.Testing`.");
        md.Should().Contain("Packages: `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, `coverlet.collector`, `AwesomeAssertions`, `Microsoft.Extensions.TimeProvider.Testing`.");
        md.Should().NotContain("class FakeTimeProvider");
    }

    [Fact]
    public async Task An_adapter_takes_every_Seam_in_its_one_constructor()
    {
        var md = await Plan(await WithGitHubOver(GitHubHandler, Clock));

        md.Should().Contain(
            "public sealed class ForOpeningReposViaGitHub(HttpMessageHandler httpMessageHandler, TimeProvider timeProvider) : ForOpeningRepos");
    }

    [Fact]
    public async Task The_specs_reference_an_adapter_with_only_platform_Seams_and_the_fakes_dont()
    {
        var md = await Plan(await WithGitHubOver(GitHubHandler));

        md.Should().Contain("| `Motif.Sketch.Fakes` | `Motif.Sketch.UseCases` |");
        md.Should().Contain(
            "| `Motif.Sketch.Specs` | `Motif.Sketch.UseCases`, `Motif.Sketch.Fakes`, `Motif.Sketch.ForOpeningRepos` |");
    }

    [Fact]
    public async Task The_same_written_fake_on_two_ports_blocks_the_plan()
    {
        var h = await WithGitHubOver(new Seam("HttpMessageHandler", Platform: true));
        h.Tasks.SetAdapterSeams(h.Adapter("SVG Files").Id, [new("HttpMessageHandler", Platform: true)]);

        var outcome = await h.Tasks.ExportPlan();

        outcome.Problems.Should().Contain(p => p.Contains("'FakeHttpMessageHandler'") && p.Contains("more than one port"));
    }

    [Fact]
    public async Task A_fake_from_a_package_can_serve_two_ports()
    {
        var h = await WithGitHubOver(Clock);
        h.Tasks.SetAdapterSeams(h.Adapter("SVG Files").Id, [Clock]);

        var md = await Plan(h);

        md.Should().Contain("Packages: `Microsoft.Extensions.TimeProvider.Testing`.");
    }

    [Fact]
    public async Task A_fake_that_cant_be_named_blocks_the_plan()
    {
        var h = await WithGitHubOver(GitHubHandler with { Fake = "42" });

        var outcome = await h.Tasks.ExportPlan();

        outcome.Succeeded.Should().BeFalse();
        outcome.Problems.Should().Contain(p => p.Contains("'42'") && p.Contains("usable code name"));
    }
}
