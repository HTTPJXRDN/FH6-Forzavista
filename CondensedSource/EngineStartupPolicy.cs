namespace ForzavistaFreeRoam;

// One launch request, consumed only by a valid first-player snapshot. Manual
// ENGINE/RESET and closing cancel it. Later status polls/car changes cannot rearm it.
internal sealed class EngineStartupPolicy
{
    internal bool Pending { get; private set; } = true;
    internal void Cancel() => Pending = false;

    internal EngineCallBinding? TakeRequest(NativeControlStatus status)
    {
        if (!Pending || !status.Ready || status.Engine is not { Available: true, Binding: { } binding } engine ||
            status.ProcessId != binding.ProcessId || status.Vehicle != binding.Vehicle ||
            status.Component != binding.Component ||
            !string.Equals(status.CarToken, binding.CarToken, StringComparison.OrdinalIgnoreCase) ||
            EngineBuildMapping.ForName(binding.BuildName) is null)
            return null;
        Pending = false;
        return engine.On ? null : binding;
    }
}
