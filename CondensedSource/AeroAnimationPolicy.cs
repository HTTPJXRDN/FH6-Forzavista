namespace ForzavistaFreeRoam;

internal static class AeroAnimationPolicy
{
    // Exact authored/clip events and live shared Autovista bindings:
    // Research/Aero-2026-10-17/{HuayraBC,SupraRZ}/archive-evidence.json.
    // Huayra has rear/front pairs; Supra has only the stock front air dam.
    private static readonly IReadOnlyDictionary<string, string[]> Sections =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["PAG_HUAYRA_16"] = ["wing", "wingF"],
            ["TOY_SUPRARZ_98"] = ["wingF"]
        };

    internal static bool HasFrontAero(string? carToken) =>
        carToken is not null && Sections.ContainsKey(carToken);

    internal static bool IsAction(string action) =>
        action.Equals("openaero", StringComparison.OrdinalIgnoreCase) ||
        action.Equals("closeaero", StringComparison.OrdinalIgnoreCase);

    internal static string[] EventsForCar(string? carToken, bool open)
    {
        var suffix = open ? "_open" : "_close";
        return carToken is not null && Sections.TryGetValue(carToken, out var stems)
            ? stems.Select(stem => stem + suffix).ToArray()
            : ["wing" + suffix];
    }
}
