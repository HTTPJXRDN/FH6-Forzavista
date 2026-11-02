namespace ForzavistaFreeRoam;

internal static class StorageAnimationPolicy
{
    // Exact MojoConfig events, matching car clips and shared Autovista keys.
    // Evidence: Research/ControlCoverage-2026-10-16/{F1,F1GT,Rivian,Acty,Stratos}. The F1's
    // generic storage pair controls its sides; the Rivian names each side.
    // Additional exact-token candidates: StorageBatch-dev74/archive-qualification.json.
    // Archive qualification is not a claim of visual verification for every car.
    private sealed record Section(string Stem, bool IncludeInExplode = true);
    private static readonly IReadOnlyDictionary<string, Section[]> Sections =
        new Dictionary<string, Section[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["MCL_F1_93"] = [new("storage"), new("storageM")],
            ["MCL_F1GT_97"] = [new("storage"), new("storageR"), new("storageL")],
            ["RIV_R1T_22"] = [new("storageL"), new("storageR")],
            ["LAN_STRATOS_74"] = [new("storage")],
            // User requests the entire working STORAGE group with EXPLODE,
            // overriding this car's stock exclusion of its main storage event.
            ["HON_ACTY_94"] = [new("storage"), new("storageR"), new("storageM")],
            // Same reviewed shared graph/event families; full group follows
            // STORAGE and EXPLODE even where the stock menu excludes a section.
            ["FER_DINO246_69"] = [new("storage")],
            ["FER_LAFERRARI_13"] = [new("storage"), new("storageR")],
            ["FOR_BRONCORAPTOR_22"] = [new("storage")],
            ["FOR_F450DRWFE_20"] = [new("storage")],
            ["HON_ACTY_JOBS_94"] = [new("storage"), new("storageR")],
            ["HON_NSXRGT_05"] = [new("storage")],
            ["HON_NSXR_05"] = [new("storage")],
            ["JAG_DTYPE_56"] = [new("storage"), new("storageR")],
            ["LAM_COUNTACH_88"] = [new("storage")],
            ["NIS_FIGARO_91"] = [new("storage")],
            ["NIS_PATROL_72"] = [new("storage")],
            ["PAG_ZONDACINQUE_09"] = [new("storageR"), new("storageL")],
            ["REN_5TURBO_80"] = [new("storage")],
            ["SAL_S7_04"] = [new("storage")],
            ["TOY_2000GT_69"] = [new("storage")],
            ["TOY_MR2SC_89"] = [new("storage")],
            ["VW_TYPE2_63"] = [new("storageR")],
            // Config labels storageL, but the keyed storage_open/close clips
            // animate boneStorageL. Use that exact generic clip pair.
            // Evidence: Research/ControlCoverage-2026-10-16/BelAir/archive-evidence.json.
            ["CHE_BELAIR_57"] = [new("storage")],
            // The local network supplies gauges; the verified current car
            // retains the shared Autovista binding for its storage clips.
            // Evidence: Research/ControlCoverage-2026-10-16/XJ220/archive-evidence.json.
            ["JAG_XJ220_93"] = [new("storage")]
        };

    internal static bool SupportsCar(string? carToken) =>
        carToken is not null && Sections.ContainsKey(carToken);

    internal static bool IsAction(string action) =>
        action.Equals("openstorage", StringComparison.OrdinalIgnoreCase) ||
        action.Equals("closestorage", StringComparison.OrdinalIgnoreCase);

    internal static string[] EventsForCar(string? carToken, bool open) =>
        BuildEvents(carToken, open, explodeOnly: false);

    // Expand configured sections with the panels. Collapse all mapped
    // sections so manually opened storage is also closed and can be untracked.
    internal static string[] EventsForExplode(string? carToken, bool open) =>
        BuildEvents(carToken, open, explodeOnly: open);

    private static string[] BuildEvents(string? carToken, bool open, bool explodeOnly)
    {
        if (carToken is null || !Sections.TryGetValue(carToken, out var sections)) return [];
        var suffix = open ? "_open" : "_close";
        return sections.Where(section => !explodeOnly || section.IncludeInExplode)
            .Select(section => section.Stem + suffix).ToArray();
    }
}
