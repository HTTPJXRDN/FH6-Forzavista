namespace ForzavistaFreeRoam;

internal sealed record NativeDriverStatus(bool Available, bool Visible, string Message);

internal static partial class NativeCarControl
{
    private static DriverVisibilityOwnership? _driverVisibilityOwnership;

    private static DriverVisibilityOwner CaptureDriverVisibility(NativeContext context, AnimationTarget target)
    {
        static bool HeapPointer(ulong value) => value is >= 0x10000000 and < 0x7FF000000000 && (value & 7) == 0;
        if (!DriverVisibilityOwner.Supports(context.Profile))
            throw new InvalidOperationException("Hide driver is not mapped for this game build.");
        var engineMap = EngineBuildMapping.ForProfile(context.Profile)
            ?? throw new InvalidOperationException("Player service is not mapped for this build.");
        bool SamePlayer()
        {
            if (ValidateAnimationTarget(context) != target) return false;
            var service = ReadUInt64(context.Handle, context.Module + engineMap.ServiceGlobalRva);
            if (!HeapPointer(service) || ReadUInt64(context.Handle, service) != context.Module + engineMap.ServiceVtableRva ||
                Read(context.Handle, service + 0x70, 1)[0] != 1 || ReadUInt64(context.Handle, service + 0x80) != 1) return false;
            var head = ReadUInt64(context.Handle, service + 0x78);
            if (!HeapPointer(head)) return false;
            var node = ReadUInt64(context.Handle, head);
            if (!HeapPointer(node) || node == head) return false;
            var player = ReadUInt64(context.Handle, node + 0x10);
            return HeapPointer(player) && ReadUInt64(context.Handle, player) == context.Module + engineMap.PlayerVtableRva &&
                ReadUInt64(context.Handle, player + 0x170) == target.Vehicle &&
                ReadUInt64(context.Handle, target.Vehicle) == context.Module + engineMap.VehicleVtableRva;
        }
        return new((at, size) => Read(context.Handle, at, size), SamePlayer,
            context.ProcessId, context.Module, target.Vehicle, target.Component, TryGetCurrentCarToken(context, target), context.Profile);
    }

    private static NativeDriverStatus InspectDriver(NativeContext context, AnimationTarget target)
    {
        try
        {
            var owner = CaptureDriverVisibility(context, target);
            return new(true, owner.Visibility() == 1,
                "Hide/show the current player's driver and equipped items without changing presentation. RESET STATE and closing restore the captured visibility.");
        }
        catch (Exception error) { return new(false, true, error.Message); }
    }

    internal static NativeDriverStatus ToggleDriverVisibility()
    {
        using var context = Locate(action: true);
        var target = ValidateAnimationTarget(context);
        var owner = CaptureDriverVisibility(context, target);
        var before = owner.Visibility();
        var desired = (byte)(1 - before);
        if (_driverVisibilityOwnership?.Binding != owner.Binding)
            _driverVisibilityOwnership = new(owner.Binding, before, before);
        // Capture before writing so RESET/exit retain ownership if verification fails.
        _driverVisibilityOwnership = _driverVisibilityOwnership with { Expected = desired };
        owner.SetVisibility((at, bytes) => Write(context.Handle, at, bytes), before, desired);
        if (desired == _driverVisibilityOwnership.Original) _driverVisibilityOwnership = null;
        SessionLog.Write("driver_visibility_changed", $"visible={desired == 1}; presentation untouched", "toggledriver",
            context.ProcessId, owner.Binding.CarToken, target.Component);
        return new(true, desired == 1, desired == 1 ? "Driver visible." : "Driver hidden; presentation unchanged.");
    }

    internal static NativeLightActionResult RestoreTrackedDriverVisibility()
    {
        if (_driverVisibilityOwnership is not { } owned) return new(true, "no tracked driver visibility");
        try
        {
            using var game = TryGetGame();
            if (game is null || game.Id != owned.Binding.ProcessId)
            {
                _driverVisibilityOwnership = null;
                return new(true, "previous driver session ended; no driver written");
            }
            using var context = Locate(action: true);
            var target = ValidateAnimationTarget(context);
            var owner = CaptureDriverVisibility(context, target);
            if (owner.Binding != owned.Binding)
            {
                _driverVisibilityOwnership = null;
                return new(true, "current car/model changed; old visibility ownership discarded");
            }
            var current = owner.Visibility();
            if (current != owned.Original)
                owner.SetVisibility((at, bytes) => Write(context.Handle, at, bytes), owned.Expected, owned.Original);
            _driverVisibilityOwnership = null;
            SessionLog.Write("driver_visibility_restored", $"original={owned.Original}; presentation untouched",
                gamePid: context.ProcessId, carToken: owner.Binding.CarToken, component: target.Component);
            return new(true, "original driver visibility restored");
        }
        catch (Exception error)
        {
            SessionLog.Write("driver_visibility_restore_failed", error.ToString());
            return new(false, "Driver visibility restore: " + error.GetBaseException().Message);
        }
    }
}
