namespace ForzavistaFreeRoam;

// Exact per-build driver/wiper methods; player/renderer ownership uses the same
// independently qualified Engine and DRL build records as the other controls.
internal sealed record VehicleEffectsBuildMapping(string Name, uint PeTimestamp, uint SizeOfImage,
    ulong DriverSetterRva, ulong DriverGetterRva, ulong WiperUpdateRva)
{
    internal static VehicleEffectsBuildMapping Steam461 { get; } = new(
        "Steam 6.461.691.0", 0x6ABA8552, 0xB3C0000, 0x45F98C0, 0x45765A0, 0x2AD4A60);
    internal static VehicleEffectsBuildMapping Steam479 { get; } = new(
        "Steam 6.479.874.0", 0x6AE1301C, 0xB3EE000, 0x4603200, 0x457FED0, 0x2AD87B0);
    internal static VehicleEffectsBuildMapping Xbox479 { get; } = new(
        "Microsoft Store 3.479.874.0", 0x6AE12FDA, 0xB3D9000, 0x4596770, 0x4513440, 0x2A594F0);
    internal static VehicleEffectsBuildMapping Steam483 { get; } = new(
        "Steam 6.483.970.0", 0x6AEA6132, 0xB3FD000, 0x32DB690, 0x1753420, 0x29C0400);
    internal static VehicleEffectsBuildMapping Xbox483 { get; } = new(
        "Microsoft Store 3.483.970.0", 0x6AEA60EB, 0xB3E7000, 0x3273E60, 0x16D8830, 0x2953DC0);
    internal static VehicleEffectsBuildMapping Steam498 { get; } = new(
        "Steam 6.498.592.0", 0x6B05E3C7, 0xB418000, 0x4611F30, 0x458EC00, 0x2AE3FA0);
    internal static VehicleEffectsBuildMapping Xbox498 { get; } = new(
        "Microsoft Store 3.498.592.0", 0x6B05E3B4, 0xB405000, 0x45A6E00, 0x4523AD0, 0x2A65490);
    internal static VehicleEffectsBuildMapping? ForProfile(GameBuildProfile profile) =>
        new[] { Steam461, Steam479, Xbox479, Steam483, Xbox483, Steam498, Xbox498 }.FirstOrDefault(map => map.Name == profile.Name &&
            map.PeTimestamp == profile.PeTimestamp && map.SizeOfImage == profile.SizeOfImage);
}
