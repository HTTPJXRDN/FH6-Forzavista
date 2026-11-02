using System.Text.Json;

namespace ForzavistaFreeRoam;

internal static class WiperCapabilities
{
    private static readonly IReadOnlyDictionary<string, int> Cars = Load();
    private static IReadOnlyDictionary<string, int> Load()
    {
        using var stream = typeof(WiperCapabilities).Assembly.GetManifestResourceStream(
            "ForzavistaFreeRoam.Animations.wiper-capabilities.json")
            ?? throw new InvalidOperationException("Wiper capability inventory missing.");
        using var document = JsonDocument.Parse(stream);
        return document.RootElement.GetProperty("Cars").EnumerateObject().ToDictionary(
            item => item.Name, item => item.Value.GetInt32(), StringComparer.OrdinalIgnoreCase);
    }
    internal static int Flags(string? token) => token is not null && Cars.TryGetValue(token, out var flags) ? flags : 0;
    internal static int Count => Cars.Count;
}

internal sealed record WiperBinding(int ProcessId, ulong Module, ulong Vehicle, ulong Component, string CarToken);

internal static class WiperStopPolicy
{
    internal static bool FinishingSweep(byte[] state)
    {
        WiperStateOwner.ValidateState(state);
        return state[21] is 2 or 3;
    }
}

internal static class WiperSpeedPolicy
{
    internal const int Default = 3;
    internal static int Level(int value) => Math.Clamp(value, 1, 5);
    internal static string Name(int value) => Level(value) switch
        { 1 => "Very slow", 2 => "Slow", 3 => "Normal", 4 => "Fast", _ => "Very fast" };
    internal static float Duration(float nativeSeconds, int level)
    {
        if (!float.IsFinite(nativeSeconds) || nativeSeconds is <= 0 or > 10)
            throw new InvalidOperationException("Native wiper sweep duration is unavailable.");
        var factor = Level(level) switch { 1 => 2f, 2 => 1.4f, 3 => 1f, 4 => 0.75f, _ => 0.5f };
        return Math.Clamp(nativeSeconds * factor, 0.15f, 5f);
    }
}

// Keep the native baseline separately from our scaled sweep, across short-lived
// process handles. Changes take effect between sweeps, never halfway through one.
internal sealed class WiperTiming
{
    internal float? NativeDuration { get; private set; }
    private bool learning;
    internal void Observe(byte[] state)
    {
        if (!learning || state[21] != 3) return;
        var duration = BitConverter.ToSingle(state, 4);
        if (float.IsFinite(duration) && duration is > 0 and <= 10)
        { NativeDuration = duration; learning = false; }
    }
    internal void LearnNextSweep() => learning = true;
}

// Only the native sweep request and captured runtime state are writable. The
// native simulation owns motion, timing, rain decisions and front/rear phase.
internal sealed class WiperStateOwner
{
    internal const ulong UpdateRva = 0x2AD4A60, StateOffset = 0x9128;
    internal static ReadOnlySpan<byte> Signature =>
        [0x48,0x89,0x5C,0x24,0x08,0x57,0x48,0x83,0xEC,0x20,0x0F,0xB6,0x91,0x78,0x92,0,0,
         0x48,0x8B,0xF9,0x0F,0xB6,0x89,0x3D,0x91,0,0,0x44,0x22,0xC2,0x85,0xC9];
    private readonly Func<ulong, int, byte[]> read;
    private readonly Func<bool> sameCar;
    private readonly byte[] original;
    private readonly VehicleEffectsBuildMapping mapping;
    internal WiperBinding Binding { get; }

    internal static bool Supports(GameBuildProfile profile) => VehicleEffectsBuildMapping.ForProfile(profile) is not null;
    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Current-player wiper owner, native code or state changed; no further sweep requested.");
    }
    internal WiperStateOwner(Func<ulong, int, byte[]> read, Func<bool> sameCar, WiperBinding binding, byte[]? captured = null, GameBuildProfile? profile = null)
    {
        this.read = read; this.sameCar = sameCar; Binding = binding;
        profile ??= GameBuildProfiles.All.First(p => p.Name == "Steam 6.461.691.0");
        mapping = VehicleEffectsBuildMapping.ForProfile(profile) ?? throw new InvalidOperationException("Wipers are not mapped for this build.");
        Require(binding.Module >= 0x10000 && binding.Vehicle is >= 0x10000000 and < 0x7FF000000000 &&
            binding.Component is >= 0x10000000 and < 0x7FF000000000 && WiperCapabilities.Flags(binding.CarToken) != 0);
        original = captured?.ToArray() ?? State();
        ValidateState(original);
        _ = State();
    }
    internal byte[] Original => original.ToArray();
    internal static void ValidateState(byte[] bytes)
    {
        Require(bytes.Length == 23);
        var values = Enumerable.Range(0, 5).Select(index => BitConverter.ToSingle(bytes, index * 4)).ToArray();
        Require(values.All(float.IsFinite) && values[0] is >= -0.1f and <= 1.1f &&
            values[1] is >= 0 and <= 10 && values[2] is >= 0 and <= 30 &&
            values[3] is >= 0.01f and <= 10 && values[4] is >= -30 and <= 30 && bytes[20] <= 1 && bytes[21] <= 3);
    }
    internal byte[] State()
    {
        Require(sameCar() && read(Binding.Module + mapping.WiperUpdateRva, Signature.Length).AsSpan().SequenceEqual(Signature));
        var bytes = read(Binding.Vehicle + StateOffset, 23);
        ValidateState(bytes);
        Require(sameCar());
        return bytes;
    }
    private void ValidateUnownedFields(byte[] bytes) => Require(
        bytes.AsSpan(12, 4).SequenceEqual(original.AsSpan(12, 4)) && bytes[22] == original[22]);

    internal bool Rearm(Action<ulong, byte[]> write, WiperTiming timing, int speed)
    {
        var bytes = State();
        ValidateUnownedFields(bytes);
        timing.Observe(bytes);
        var engine = read(Binding.Vehicle + 0x9278, 1);
        Require(engine.Length == 1 && engine[0] <= 1);
        if (engine[0] == 0 || bytes[21] >= 2) return false;
        // Re-read just before requesting a sweep: never rewind one in progress.
        bytes = State();
        ValidateUnownedFields(bytes);
        if (bytes[21] >= 2 || read(Binding.Vehicle + 0x9278, 1)[0] == 0) return false;
        Require(sameCar());
        if (speed == WiperSpeedPolicy.Default || timing.NativeDuration is null)
        {
            timing.LearnNextSweep();
            write(Binding.Vehicle + 0x913D, [2]);
        }
        else
        {
            // State 3 is the same native sweep entered by state 2. Supply its
            // duration only while parked; the engine still advances phase/time.
            var duration = WiperSpeedPolicy.Duration(timing.NativeDuration.Value, speed);
            write(Binding.Vehicle + 0x912C, BitConverter.GetBytes(duration));
            bytes = State();
            ValidateUnownedFields(bytes);
            if (bytes[21] >= 2 || read(Binding.Vehicle + 0x9278, 1)[0] == 0) return false; // Native weather/engine changed.
            Require(sameCar());
            var start = new byte[6]; start[4] = bytes[20]; start[5] = 3;
            write(Binding.Vehicle + 0x9138, start);
        }
        _ = State(); // Native may already have advanced to state 3.
        return true;
    }

    internal bool ParkedForAuto()
    {
        var bytes = State();
        ValidateUnownedFields(bytes);
        return !WiperStopPolicy.FinishingSweep(bytes) && Math.Abs(BitConverter.ToSingle(bytes, 0)) <= 0.001f;
    }

    internal void Restore(Action<ulong, byte[]> write)
    {
        ValidateUnownedFields(State());
        // Restore captured timer/flags/state first, followed by phase and native
        // durations. Never overwrite timing scale, config, engine or presentation.
        write(Binding.Vehicle + 0x9138, original.AsSpan(16, 6).ToArray());
        ValidateUnownedFields(State());
        write(Binding.Vehicle + StateOffset, original.AsSpan(0, 12).ToArray());
        ValidateUnownedFields(State());
        // AUTO can immediately advance these fields again in rain. Successful
        // bounded writes + a valid same-owner state are the restore contract;
        // freezing the captured phase for byte equality would break AUTO.
    }
}
