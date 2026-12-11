using ClearMeasure.Bootcamp.Core.Services;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Services;

[TestFixture]
public class QrCodeSvgGeneratorTests
{
    [Test]
    public void GenerateSvg_Should_ReturnSvgDocument_When_ContentIsValid()
    {
        var svg = QrCodeSvgGenerator.GenerateSvg("https://example.test/workorder/manage/WO-001?mode=Edit");

        svg.ShouldStartWith("<svg");
        svg.ShouldContain("xmlns=\"http://www.w3.org/2000/svg\"");
        svg.ShouldContain("<rect");
        svg.TrimEnd().ShouldEndWith("</svg>");
    }

    [Test]
    public void GenerateSvg_Should_BeDeterministic_When_SameContentTwice()
    {
        const string content = "https://example.test/workorder/manage/WO-001?mode=Edit";

        var first = QrCodeSvgGenerator.GenerateSvg(content);
        var second = QrCodeSvgGenerator.GenerateSvg(content);

        first.ShouldBe(second);
    }

    [Test]
    public void GenerateSvg_Should_Differ_When_ContentDiffers()
    {
        var first = QrCodeSvgGenerator.GenerateSvg("https://example.test/workorder/manage/WO-001?mode=Edit");
        var second = QrCodeSvgGenerator.GenerateSvg("https://example.test/workorder/manage/WO-002?mode=Edit");

        first.ShouldNotBe(second);
    }

    [Test]
    public void GenerateSvg_Should_ScaleWithModuleSizeAndQuietZone_When_DimensionsRequested()
    {
        var small = QrCodeSvgGenerator.GenerateSvg("WO-001", moduleSizePx: 5, quietZoneModules: 0);
        var large = QrCodeSvgGenerator.GenerateSvg("WO-001", moduleSizePx: 10, quietZoneModules: 0);
        var quiet = QrCodeSvgGenerator.GenerateSvg("WO-001", moduleSizePx: 5, quietZoneModules: 4);

        (WidthOf(small) * 2).ShouldBe(WidthOf(large));
        (ViewBoxModulesOf(quiet) - ViewBoxModulesOf(small)).ShouldBe(8); // 4 quiet-zone modules per side
    }

    private static int WidthOf(string svg) =>
        int.Parse(System.Text.RegularExpressions.Regex.Match(svg, "width=\"(\\d+)\"").Groups[1].Value);

    private static int ViewBoxModulesOf(string svg) =>
        int.Parse(System.Text.RegularExpressions.Regex.Match(svg, "viewBox=\"0 0 (\\d+)").Groups[1].Value);

    [Test]
    public void GenerateSvg_Should_Throw_When_ContentIsMissing()
    {
        Should.Throw<ArgumentException>(() => QrCodeSvgGenerator.GenerateSvg(""));
        Should.Throw<ArgumentNullException>(() => QrCodeSvgGenerator.GenerateSvg(null!));
    }
}