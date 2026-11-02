namespace ForzavistaFreeRoam;

// Keep animation completion separate from the cancellable cleanup request.
// Closing another panel must not cut short a roof that is still folding.
internal sealed class PanelPresentationTiming
{
    private readonly Func<long> _now;
    private long _roofCloseUntil;

    internal PanelPresentationTiming(Func<long>? now = null) =>
        _now = now ?? (() => Environment.TickCount64);

    internal int RemainingCloseMilliseconds =>
        (int)Math.Clamp(_roofCloseUntil - _now(), 0, int.MaxValue);

    internal int RestoreDelayMilliseconds => Math.Max(3000, RemainingCloseMilliseconds);

    // Call only after successful native event delivery. Ordinary panel actions
    // retain any existing deadline; reopening the roof supersedes its close.
    internal void RecordAction(string? carToken, string action)
    {
        if (action.Equals("openroof", StringComparison.OrdinalIgnoreCase) ||
            action.Equals("explode", StringComparison.OrdinalIgnoreCase))
            Clear();
        else if (action.Equals("closeroof", StringComparison.OrdinalIgnoreCase) ||
                 action.Equals("implode", StringComparison.OrdinalIgnoreCase))
            _roofCloseUntil = _now() + RoofAnimationPolicy.CloseCompletionMilliseconds(carToken);
    }

    internal void Clear() => _roofCloseUntil = 0;
}
