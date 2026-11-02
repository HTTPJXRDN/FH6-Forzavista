namespace ForzavistaFreeRoam;

internal static class VentAnimationPolicy
{
    // Steam archive survey: Research/Vents-2026-10-16/archive-evidence.json.
    // These MojoConfig files explicitly expose AutovistaEvent Name="vent",
    // ToggleOnExplode="True", with matching open/close keys in network.netd.
    // Cosmetic vent meshes or speed-driven aero alone do not establish support.
    internal static bool SupportsCar(string? carToken) =>
        string.Equals(carToken, "LAM_LP6704SV_10", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(carToken, "LAM_LP7004_12", StringComparison.OrdinalIgnoreCase);

    internal static bool IsAction(string action) =>
        action.Equals("openvents", StringComparison.OrdinalIgnoreCase) ||
        action.Equals("closevents", StringComparison.OrdinalIgnoreCase);
}
