namespace ForzavistaFreeRoam;

internal sealed partial class MaxDetailController
{
    private CarDetailOverrideLease? _carDetail;

    private NativeMaxDetailStatus CarDetailStatus(IMaxDetailRenderSession session)
    {
        if (_carDetail is { } tracked && !tracked.SameProcess(session.Identity)) _carDetail = null;
        var lease = _carDetail;
        var available = session.Identity.Controller != 0 && CanRequestCarDetail(session, session.ReadState());
        var message = lease switch
        {
            { CleanupPending: true } => "Car detail cleanup needs a retry. Use OFF or RESET STATE.",
            { Applied: true } => "Full car detail is active. It pauses in cockpit and resumes in exterior cameras or Photo Mode.",
            not null => "MAX DETAIL is on and paused in this view. It resumes in exterior cameras or Photo Mode.",
            _ when available => "Full car detail in exterior cameras and Photo Mode, with normal detail in cockpit.",
            _ => "MAX DETAIL requires settled Free Roam or Photo Mode."
        };
        return new(lease?.Applied == true, lease is not null || available, message,
            Requested: lease is not null, Resuming: lease is { Applied: false }, CameraAware: true);
    }

    private static bool CanRequestCarDetail(IMaxDetailRenderSession session, RenderModeState state) =>
        state.Pending == 0 && state.Option == 0 &&
        (state.Current == session.Modes.FreeRoam || state.Current == session.Modes.Photo);

    private static bool ApplyCarDetailInView(IMaxDetailRenderSession session, CarDetailOverrideMemory memory,
        CarDetailOverrideLease lease, RenderModeState state)
    {
        if (state.Option != 0 || state.Current != session.Modes.Photo && state.Current != session.Modes.FreeRoam)
            return false;
        if (state.Pending != 0) return lease.Applied;
        return state.Current == session.Modes.Photo || memory.IsExteriorCamera();
    }

    private MaxDetailResult EnableCarDetail(IMaxDetailRenderSession session, CarDetailOverrideMemory memory)
    {
        if (_carDetail is { } existing && existing.SameProcess(session.Identity))
            return new(false, true, "MAX DETAIL is already tracked. Use OFF or RESET STATE first.");
        _carDetail = null;
        if (session.Identity.Controller == 0)
            return new(false, false, "Wait for Free Roam or Photo Mode to finish loading.");
        var state = session.ReadState();
        if (!CanRequestCarDetail(session, state))
            return new(false, false, "Wait for Free Roam or Photo Mode to finish loading.");

        memory.VerifyNativeReaders();
        var binding = memory.Bind();
        var original = memory.Read(binding);
        var min = (uint)original.Lod;
        var max = (uint)(original.Lod >> 32);
        if (original.Bits != 0 || min > max || max > 6 || original.Draw > 1)
            return new(false, false, "The game's render override already uses these settings or contains unexpected values.");

        if (session.ReadState() != state)
            return new(false, false, "The view changed before enabling MAX DETAIL. Try again in the settled view.");
        var lease = _carDetail = new(session.Identity, binding, original);
        try
        {
            lease.Update(memory, ApplyCarDetailInView(session, memory, lease, state));
            return new(true, true, lease.Applied
                ? "MAX DETAIL enabled for the current car view."
                : "MAX DETAIL is on and will resume in exterior cameras or Photo Mode.");
        }
        catch (Exception error)
        {
            return RecoverCarDetail(session, error);
        }
    }

    private MaxDetailResult? ContinueCarDetail(Func<bool>? shouldYield)
    {
        if (_carDetail is not { CleanupPending: false } lease || shouldYield?.Invoke() == true) return null;
        using var session = openSession(true);
        if (session is null || !lease.SameProcess(session.Identity))
        {
            _carDetail = null;
            return new(true, false, "The previous game session ended. MAX DETAIL is off.");
        }
        if (session.CarDetailOverride is not { } memory)
        {
            lease.CleanupPending = true;
            return new(false, true, "The render override binding is unavailable. Use OFF or RESET STATE to retry cleanup.");
        }

        try
        {
            RenderModeState? state = session.Identity.Controller == 0 ? null : session.ReadState();
            var apply = state is { } current && ApplyCarDetailInView(session, memory, lease, current);
            if (shouldYield?.Invoke() == true || state is not null && session.ReadState() != state) return null;
            if (!lease.Update(memory, apply)) return null;
            return new(true, true, apply ? "MAX DETAIL resumed in this view." : "MAX DETAIL paused for this view.");
        }
        catch (Exception error)
        {
            return RecoverCarDetail(session, error);
        }
    }

    private MaxDetailResult RestoreCarDetail(IMaxDetailRenderSession? session)
    {
        if (_carDetail is not { } lease) return new(true, false, "MAX DETAIL is off.");
        if (session is null || !lease.SameProcess(session.Identity))
        {
            _carDetail = null;
            return new(true, false, "The previous game session ended. MAX DETAIL is off.");
        }
        lease.CleanupPending = true;
        try
        {
            var memory = session.CarDetailOverride ??
                throw new InvalidOperationException("The verified render settings are unavailable.");
            lease.Restore(memory);
            _carDetail = null;
            return new(true, false, "Original car detail settings verified restored.");
        }
        catch (Exception error)
        {
            return new(false, true, "Car detail cleanup could not be verified: " + error.GetBaseException().Message);
        }
    }

    private MaxDetailResult RecoverCarDetail(IMaxDetailRenderSession session, Exception error)
    {
        var restore = RestoreCarDetail(session);
        return new(false, restore.On, error.GetBaseException().Message + " " + restore.Message);
    }
}
