using QRCoder;

namespace ClearMeasure.Bootcamp.Core.Services;

/// <summary>
/// Renders a QR code for a string payload as inline SVG markup. Pure managed code
/// (no System.Drawing), so it works in Blazor WebAssembly as well as on the server.
/// </summary>
public static class QrCodeSvgGenerator
{
    /// <summary>Side length in pixels of one QR module in the rendered SVG.</summary>
    public const int DefaultModuleSizePx = 4;

    /// <summary>Quiet-zone border (in modules) required around every QR code.</summary>
    public const int DefaultQuietZoneModules = 4;

    /// <summary>
    /// Generates SVG markup encoding <paramref name="content"/>.
    /// </summary>
    /// <exception cref="ArgumentException">When <paramref name="content"/> is null or empty.</exception>
    public static string GenerateSvg(
        string content,
        int moduleSizePx = DefaultModuleSizePx,
        int quietZoneModules = DefaultQuietZoneModules)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        ArgumentOutOfRangeException.ThrowIfLessThan(moduleSizePx, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(quietZoneModules);

        using var generator = new QRCodeGenerator();
        var qrCode = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
        var matrix = qrCode.ModuleMatrix;
        var moduleCount = matrix.Count;
        var totalModules = moduleCount + (quietZoneModules * 2);
        var sizePx = totalModules * moduleSizePx;

        var svg = new System.Text.StringBuilder();
        svg.Append("<svg xmlns=\"http://www.w3.org/2000/svg\"");
        svg.Append($" width=\"{sizePx}\" height=\"{sizePx}\"");
        svg.Append($" viewBox=\"0 0 {totalModules} {totalModules}\"");
        svg.Append(" shape-rendering=\"crispEdges\" role=\"img\">");
        svg.Append($"<rect width=\"{totalModules}\" height=\"{totalModules}\" fill=\"#ffffff\"/>");
        svg.Append("<g fill=\"#000000\">");

        for (var y = 0; y < moduleCount; y++)
        {
            for (var x = 0; x < moduleCount; x++)
            {
                if (!matrix[y][x])
                {
                    continue;
                }

                var px = (x + quietZoneModules) * moduleSizePx;
                var py = (y + quietZoneModules) * moduleSizePx;
                svg.Append($"<rect x=\"{px}\" y=\"{py}\" width=\"{moduleSizePx}\" height=\"{moduleSizePx}\"/>");
            }
        }

        svg.Append("</g></svg>");
        return svg.ToString();
    }
}