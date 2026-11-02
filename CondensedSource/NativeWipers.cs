namespace ForzavistaFreeRoam;

internal sealed record NativeWiperStatus(bool Available, bool Manual, bool NeedsReset, string Message, bool Stopping = false);

internal static partial class NativeCarControl
{
    private sealed record WiperOwnership(WiperBinding Binding, byte[] Original, WiperTiming Timing);
    private static readonly object WiperLock = new();
    private static WiperOwnership? _wiperOwnership;
    private static bool _manualWipers, _stoppingWipers;
    private static string? _wiperFailure;

    private static WiperBinding CurrentWiperBinding(NativeContext context, AnimationTarget target) =>
        new(context.ProcessId, context.Module, target.Vehicle, target.Component,
            (TryGetCurrentCarToken(context, target) ?? "").ToUpperInvariant());

    private static WiperStateOwner CaptureWipers(NativeContext context, AnimationTarget target, byte[]? original = null)
    {
        if (!WiperStateOwner.Supports(context.Profile))
            throw new InvalidOperationException("Manual wipers are not mapped for this game build.");
        var binding = CurrentWiperBinding(context, target);
        if (WiperCapabilities.Flags(binding.CarToken) == 0)
            throw new InvalidOperationException("No authored wiper animation found for this car.");
        var engineMap = EngineBuildMapping.ForProfile(context.Profile)
            ?? throw new InvalidOperationException("Player service is not mapped for this build.");
        bool SamePlayer()
        {
            // Selected-car and local-player checks agree before every mutation.
            if (ValidateAnimationTarget(context) != target || CurrentWiperBinding(context, target) != binding) return false;
            var service = ReadUInt64(context.Handle, context.Module + engineMap.ServiceGlobalRva);
            if (service < 0x10000000 || ReadUInt64(context.Handle, service) != context.Module + engineMap.ServiceVtableRva ||
                Read(context.Handle, service + 0x70, 1)[0] != 1 || ReadUInt64(context.Handle, service + 0x80) != 1) return false;
            var head = ReadUInt64(context.Handle, service + 0x78);
            if (head < 0x10000000) return false;
            var node = ReadUInt64(context.Handle, head);
            if (node < 0x10000000 || node == head) return false;
            var player = ReadUInt64(context.Handle, node + 0x10);
            return player >= 0x10000000 && ReadUInt64(context.Handle, player) == context.Module + engineMap.PlayerVtableRva &&
                ReadUInt64(context.Handle, player + 0x170) == target.Vehicle &&
                ReadUInt64(context.Handle, target.Vehicle) == context.Module + engineMap.VehicleVtableRva;
        }
        return new((at, size) => Read(context.Handle, at, size), SamePlayer, binding, original, context.Profile);
    }

    private static NativeWiperStatus InspectWipers(NativeContext context, AnimationTarget target)
    {
        lock (WiperLock)
        {
            try
            {
                var owner = CaptureWipers(context, target);
                bool ours = _wiperOwnership?.Binding == owner.Binding;
                return new(true, ours && _manualWipers, ours && _wiperFailure is not null,
                    ours && _wiperFailure is not null ? _wiperFailure : ours && _stoppingWipers ? "Finishing the current sweep, then returning to AUTO. Press again to resume." :
                    "AUTO follows the game/weather. ON sweeps the authored wipers while the engine runs. Speed changes apply to the next sweep; the first learns native timing. Turning OFF lets the current sweep park before AUTO resumes. RESET STATE and closing restore captured state.", ours && _stoppingWipers);
            }
            catch (Exception error) { return new(false, false, false, error.Message); }
        }
    }

    internal static void ReconcileTrackedWipers(int? pid, ulong? vehicle, ulong? component, string? token)
    {
        lock (WiperLock)
        {
            if (_wiperOwnership is not { } owned || owned.Binding.ProcessId == pid &&
                owned.Binding.Vehicle == vehicle && owned.Binding.Component == component &&
                string.Equals(owned.Binding.CarToken, token, StringComparison.OrdinalIgnoreCase)) return;
            ClearWipers(); // Old pointers are never revisited after a selected-car change.
            SessionLog.Write("wiper_owner_discarded", "Current car/session changed; no old-address writes.");
        }
    }
    private static void ClearWipers()
    { _wiperOwnership = null; _manualWipers = false; _stoppingWipers = false; _wiperFailure = null; }

    internal static NativeWiperStatus ToggleWipers(int speed)
    {
        lock (WiperLock)
        {
            if (_wiperOwnership is not null)
            {
                if (_wiperFailure is not null)
                {
                    var result = RestoreTrackedWipers();
                    return new(true, false, !result.Success, result.Message);
                }
                _manualWipers = !_manualWipers;
                _stoppingWipers = !_manualWipers;
                SessionLog.Write("wipers_changed", _stoppingWipers ? "Finish current sweep, then AUTO" : "Pending stop cancelled; manual ON", "togglewipers");
                return new(true, _manualWipers, false, _stoppingWipers
                    ? "Finishing the current sweep, then returning to AUTO. Press again to resume."
                    : "Manual wipers ON. AUTO lets the current sweep finish.", _stoppingWipers);
            }
            using var context = Locate(action: true);
            var target = ValidateAnimationTarget(context);
            var owner = CaptureWipers(context, target);
            // Own cleanup before requesting even the first sweep; partial writes
            // must remain recoverable by AUTO/RESET/exit.
            _wiperOwnership = new(owner.Binding, owner.Original, new());
            _manualWipers = true; _stoppingWipers = false; _wiperFailure = null;
            try { owner.Rearm((at, bytes) => Write(context.Handle, at, bytes), _wiperOwnership.Timing, WiperSpeedPolicy.Level(speed)); }
            catch (Exception error)
            {
                _manualWipers = false; _stoppingWipers = false; _wiperFailure = "Wipers paused; use RESET STATE: " + error.GetBaseException().Message;
                throw;
            }
            SessionLog.Write("wipers_changed", $"manual=true; speed={WiperSpeedPolicy.Level(speed)}; native clock; presentation untouched",
                "togglewipers", context.ProcessId, owner.Binding.CarToken, target.Component);
            return new(true, true, false, "Manual wipers ON. AUTO lets the current sweep park, then resumes weather control.");
        }
    }

    internal static NativeWiperStatus TickWipers(int speed)
    {
        lock (WiperLock)
        {
            if (_wiperOwnership is not { } owned || !_manualWipers && !_stoppingWipers)
                return new(true, false, _wiperFailure is not null, _wiperFailure ?? "Wipers AUTO.");
            try
            {
                using var context = Locate(action: true);
                var target = ValidateAnimationTarget(context);
                if (CurrentWiperBinding(context, target) != owned.Binding)
                { ClearWipers(); return new(false, false, false, "Car/session changed; manual wipers released without old-address writes."); }
                var owner = CaptureWipers(context, target, owned.Original);
                if (_stoppingWipers)
                {
                    if (!owner.ParkedForAuto())
                        return new(true, false, false, "Finishing the current sweep, then returning to AUTO. Press again to resume.", true);
                    // The native sweep has completed. Relinquish rearming instead
                    // of rewinding to a captured mid-sweep pose (e.g. in rain).
                    // Native AUTO supplies duration afresh at its next sweep.
                    ClearWipers();
                    SessionLog.Write("wipers_auto", "Sweep parked; released to native weather control without rewinding phase.",
                        gamePid: context.ProcessId, carToken: owner.Binding.CarToken, component: target.Component);
                    return new(true, false, false, "Wipers AUTO; current sweep finished and parked.");
                }
                owner.Rearm((at, bytes) => Write(context.Handle, at, bytes), owned.Timing, WiperSpeedPolicy.Level(speed));
                return new(true, true, false, "Manual wipers ON. AUTO lets the current sweep park, then resumes weather control.");
            }
            catch (Exception error)
            {
                _manualWipers = false; _stoppingWipers = false;
                _wiperFailure = "Wipers paused; use RESET STATE: " + error.GetBaseException().Message;
                SessionLog.Write("wiper_update_stopped", error.ToString());
                return new(true, false, true, _wiperFailure);
            }
        }
    }

    internal static NativeLightActionResult RestoreTrackedWipers()
    {
        lock (WiperLock)
        {
            if (_wiperOwnership is not { } owned) return new(true, "no tracked wipers");
            _manualWipers = false; _stoppingWipers = false;
            try
            {
                using var game = TryGetGame();
                if (game is null || game.Id != owned.Binding.ProcessId)
                { ClearWipers(); return new(true, "previous wiper session ended; no writes"); }
                using var context = Locate(action: true);
                var target = ValidateAnimationTarget(context);
                if (CurrentWiperBinding(context, target) != owned.Binding)
                { ClearWipers(); return new(true, "car/component changed; old wiper state discarded without writes"); }
                var owner = CaptureWipers(context, target, owned.Original);
                owner.Restore((at, bytes) => Write(context.Handle, at, bytes));
                ClearWipers();
                SessionLog.Write("wipers_restored", "Captured native state restored; AUTO resumed; presentation/weather/engine untouched.",
                    gamePid: context.ProcessId, carToken: owner.Binding.CarToken, component: target.Component);
                return new(true, "Wipers AUTO; captured native state restored.");
            }
            catch (Exception error)
            {
                _wiperFailure = "Wiper restoration needs retry: " + error.GetBaseException().Message;
                SessionLog.Write("wiper_restore_failed", error.ToString());
                return new(false, _wiperFailure);
            }
        }
    }
}
