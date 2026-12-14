namespace Motif.Sketch.BrowserSpecs;

[Collection(SiteCollection.Name)]
public sealed class TheSketchDivider(Site site)
{
    [Theory]
    [InlineData(375, "Show the ports-and-adapters sketch")]
    [InlineData(637, "Show the ports-and-adapters sketch")]
    [InlineData(1280, "Ports and adapters (Alt+3)")]
    [InlineData(1280, "Side by side (Alt+2)")]
    public async Task Spans_the_full_canvas_height(int width, string layoutControl)
    {
        await using var profile = await site.Profile(width);
        var page = await site.Open(profile, "#example");
        await page.GetByTitle(layoutControl, new() { Exact = true }).ClickAsync();

        var sketch = page.Locator(".pane.sketch .canvas svg.scene");
        await Assertions.Expect(sketch).ToBeVisibleAsync();
        var spansCanvas = await sketch.EvaluateAsync<bool>("""
            svg => {
                const lines = svg.querySelectorAll(':scope > line.divider');
                if (lines.length !== 1 || svg.querySelector(':scope > line.screen-only')) return false;
                const line = lines[0];
                const view = svg.viewBox.baseVal;
                return getComputedStyle(line).display !== 'none'
                    && line.y1.baseVal.value <= view.y && line.y2.baseVal.value >= view.y + view.height;
            }
            """);
        spansCanvas.Should().BeTrue("the sketch needs one divider across the full visible canvas");
    }
}
