namespace ForzavistaFreeRoam;

// Visibility is on the selected CarModel, not an individual garment or a shared
// model resource. Scene/driver objects may reload while this same car survives.
internal sealed record DriverVisibilityBinding(int ProcessId, ulong Module, ulong Vehicle,
    ulong Component, ulong Proxy, ulong Model, string? CarToken);

internal sealed record DriverVisibilityOwnership(DriverVisibilityBinding Binding, byte Original, byte Expected);

internal sealed class DriverVisibilityOwner
{
    private readonly Func<ulong, int, byte[]> read;
    private readonly Func<bool> sameCar;
    private readonly VehicleEffectsBuildMapping mapping;
    private readonly DrlBuildMapping render;
    internal DriverVisibilityBinding Binding { get; }
    internal const ulong SetterRva = 0x45F98C0, GetterRva = 0x45765A0;
    private static readonly byte[] Setter = [0x88, 0x91, 0x60, 0x05, 0, 0, 0xC3];
    private static readonly byte[] Getter = [0x0F, 0xB6, 0x81, 0x60, 0x05, 0, 0, 0xC3];
    private static bool Heap(ulong value) => value is >= 0x10000000 and < 0x7FF000000000 && (value & 7) == 0;
    private static void Require(bool valid)
    {
        if (!valid) throw new InvalidOperationException("Current-player driver visibility owner or native methods changed; no writes.");
    }
    private ulong Q(ulong at)
    {
        var data = read(at, 8);
        Require(data.Length == 8);
        return BitConverter.ToUInt64(data);
    }

    internal static bool Supports(GameBuildProfile profile) =>
        VehicleEffectsBuildMapping.ForProfile(profile) is not null && DrlBuildMapping.ForProfile(profile) is not null &&
        EngineBuildMapping.ForProfile(profile) is not null;

    internal DriverVisibilityOwner(Func<ulong, int, byte[]> read, Func<bool> sameCar,
        int processId, ulong module, ulong vehicle, ulong component, string? carToken, GameBuildProfile? profile = null)
    {
        this.read = read; this.sameCar = sameCar;
        profile ??= GameBuildProfiles.All.First(p => p.Name == "Steam 6.461.691.0");
        mapping = VehicleEffectsBuildMapping.ForProfile(profile) ?? throw new InvalidOperationException("Driver visibility is not mapped for this build.");
        render = DrlBuildMapping.ForProfile(profile) ?? throw new InvalidOperationException("Driver renderer is not mapped for this build.");
        Require(sameCar() && module >= 0x10000 && Heap(vehicle) && Heap(component));
        var proxy = Q(vehicle + 0x7918);
        Require(Heap(proxy) && Q(component + 0xB8) == proxy && Q(proxy) == module + render.RenderProxyVtableRva);
        var model = Q(proxy + 8);
        Require(Heap(model) && Q(model) == module + render.PlayerRenderModelVtableRva);
        Binding = new(processId, module, vehicle, component, proxy, model, carToken);
        Validate();
    }

    internal void Validate()
    {
        var b = Binding;
        Require(sameCar() && Q(b.Vehicle + 0x7918) == b.Proxy && Q(b.Component + 0xB8) == b.Proxy &&
            Q(b.Proxy) == b.Module + render.RenderProxyVtableRva && Q(b.Proxy + 8) == b.Model && Q(b.Model) == b.Module + render.PlayerRenderModelVtableRva &&
            Q(b.Module + render.PlayerRenderModelVtableRva + 0x478) == b.Module + mapping.DriverSetterRva &&
            Q(b.Module + render.PlayerRenderModelVtableRva + 0x480) == b.Module + mapping.DriverGetterRva &&
            read(b.Module + mapping.DriverSetterRva, Setter.Length).SequenceEqual(Setter) &&
            read(b.Module + mapping.DriverGetterRva, Getter.Length).SequenceEqual(Getter) && sameCar());
    }

    internal byte Visibility()
    {
        Validate();
        var bytes = read(Binding.Model + 0x560, 1);
        Require(bytes.Length == 1 && bytes[0] <= 1);
        return bytes[0];
    }

    internal void SetVisibility(Action<ulong, byte[]> write, byte expected, byte desired)
    {
        Require(expected <= 1 && desired <= 1 && Visibility() == expected);
        Validate();
        write(Binding.Model + 0x560, [desired]);
        Require(Visibility() == desired);
    }
}
