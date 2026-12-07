namespace Orgodesk.App;

/// <summary>
/// Orgodesk itself is free, every feature, with no trial and no key (Rex, 2026-12-07, suite release/ROLLOUT-PLAN.md
/// decision 4). The only paid part is the AI connection (command mode through OrgoAI), sold as the suite bundle.
/// </summary>
internal static class Sales
{
    /// <summary>Orgodesk's page; an update link may point at its host (UpdateChecker).</summary>
    public const string StoreUrl = "https://rexochango.gumroad.com/l/orgodesk";
    public const string SupportEmail = "support@crc-solutions.org";
    /// <summary>
    /// Address of the version file Orgodesk reads once a day to say "a new version is out", e.g.
    /// {"version":"1.0.1","url":"https://.../download page","notes":"What changed"}. Must be https.
    /// Empty = no update check and no update entries in the menus.
    /// </summary>
    public const string UpdateUrl = "";

    /// <summary>
    /// The AI connection (suite PLAN.md amendment "AI only in the suite bundle"; crc-appshell DESIGN.md D-3 to D-9 and
    /// D-11, kit-1.10): command mode needs the suite bundle's key or the suite's 30-day trial, then is read-only (list and
    /// status). Orgodesk has no AI product of its own: the bundle's id lives in the kit (<c>OrgoSuite.BundleProductId</c>).
    /// The app's window and tray never ask it.
    /// </summary>
    public static readonly Crc.AppShell.Commands.CommandSales Commands = new("Orgodesk", DevBuild);

#if DEBUG
    /// <summary>A Debug build is a development build: command mode open, no AI-connection check (D-11). Never ship one.</summary>
    public const bool DevBuild = true;
#else
    public const bool DevBuild = false;
    // D-9 as amended by D-11 (Rex 2026-11-23): a Release build stops here (CS0020, division by constant zero) while the
    // suite bundle's product id is empty, so a release never ships the AI connection free. Fill it in (Gumroad, in the kit).
    private const int ReleaseNeedsTheBundleId = 1 / (Crc.AppShell.Commands.OrgoSuite.BundleProductId == "" ? 0 : 1);
#endif
}
