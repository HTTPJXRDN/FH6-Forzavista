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
    internal static VehicleEffectsBuildMapping? ForProfile(GameBuildProfile profile) =>
        new[] { Steam461, Steam479, Xbox479 }.FirstOrDefault(map => map.Name == profile.Name &&
            map.PeTimestamp == profile.PeTimestamp && map.SizeOfImage == profile.SizeOfImage);
}
