namespace ForzavistaFreeRoam;

internal static class RoofAnimationPolicy
{
    // Authored roof routes with current-car binding evidence. The One:1 leaves fixed-body roof meshes
    // visible, including its cockpit lining; the user requested it disabled.
    // Evidence: Research/Roofs-2026-10-17/One1/mesh-coverage.json.
    internal static bool SupportsCar(string? carToken) =>
        string.Equals(carToken, "KOE_AGERARS_17", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "KOE_AGERA_11", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "FOR_2069_BRONCOR_20", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "RJ_37_PRO4_20", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "MAZ_MX5_13", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "HON_S2000_03", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "FIA_595SS_68", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "TOY_MR2SC_89", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "TOY_MR2GT_95", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "NIS_FAIRLADYZVSTWINTURBO_94", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "MAS_MC12_04", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "VW_TYPE2_63", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "CHE_CORVETTEERAY_23", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "CHE_CORVETTEZ06_15", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "CHE_CORVETTEZR1_19", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "CHE_CORVETTE_20", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "CHE_CORVETTEZR1_70", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "PON_FIREBIRDTRANSAM_77", StringComparison.OrdinalIgnoreCase);

    internal static bool IsDisabledCar(string? carToken) =>
        string.Equals(carToken, "KOE_ONE_15", StringComparison.OrdinalIgnoreCase);

    // MAZ_MX5_13 roof_close has 351 samples over 11.666667 seconds.
    // Allow completion plus a short update margin before releasing presentation.
    // Other qualified roofs retain the existing three-second cleanup grace.
    internal static int CloseCompletionMilliseconds(string? carToken) =>
        string.Equals(carToken, "MAZ_MX5_13", StringComparison.OrdinalIgnoreCase) ? 12500 : 0;

    internal static void EnsureEnabled(string? carToken)
    {
        if (IsDisabledCar(carToken))
            throw new InvalidOperationException("Roof control is disabled for the One:1 because its roof meshes do not fully remove.");
    }

    internal static bool IsAction(string action) =>
        action.Equals("openroof", StringComparison.OrdinalIgnoreCase) ||
        action.Equals("closeroof", StringComparison.OrdinalIgnoreCase);

    internal static string[] EventsForCar(string? carToken, bool open) =>
        SupportsCar(carToken) ? [open ? "roof_open" : "roof_close"] : [];

    // The user requested mapped roofs in both whole-car controls, overriding
    // the authored EXPLODE exclusion. Exact-car gating also keeps disabled
    // or unreviewed roofs out of both dispatch and cleanup plans.
    internal static string[] EventsForExplode(string? carToken, bool open) =>
        EventsForCar(carToken, open);
}
