namespace ClearMeasure.Bootcamp.Core.FeatureFlags;

/// <summary>
/// Canonical names of application feature flags (kebab-case keys). UI surfaces gate on
/// these names; the server catalog (UI.Api FeatureFlagsCatalog) and the appsettings
/// FeatureFlags section use the same keys.
/// </summary>
public static class FeatureFlagNames
{
    /// <summary>Printable work order view at /workorder/print/{number}.</summary>
    public const string WorkOrderPrint = "work-order-print";

    /// <summary>
    /// QR code deep link on the printable work order that opens the work order's
    /// manage page when scanned.
    /// </summary>
    public const string QrCodes = "qr-codes";
}