namespace ForzavistaFreeRoam;

internal sealed partial class MaxDetailController
{
    private sealed record FollowIntent(RenderModeIdentity Identity, ulong Root, ulong Table, int View);
    private sealed record FollowCandidate(RenderModeState State, MaxDetailSceneState Scene, long Since);
    private readonly Func<long> _continuationClock = continuationClock ?? (() => Environment.TickCount64);
    private FollowIntent? _autoFollow;
    private FollowCandidate? _followCandidate;
    private bool _sawFollowViewChange;
    private sealed record KnownView(RenderModeIdentity Identity, ulong Root, ulong Table, int Mode);
    private KnownView? _normalView;
    internal const long ContinuationSettleMilliseconds = 250;

    private void ClearAutoFollow()
    {
        _autoFollow = null;
        _followCandidate = null;
        _sawFollowViewChange = false;
    }

    private void ArmAutoFollow(IMaxDetailRenderSession session, RenderModeState normal, MaxDetailSceneState? scene)
    {
        if (scene is not { Root: not 0, Table: not 0 } view) return;
        var fromFreeRoam = normal.Current == session.Modes.FreeRoam && view.Kind == MaxDetailSceneKind.Empty;
        var fromPhoto = normal.Current == session.Modes.Photo && view.Kind == MaxDetailSceneKind.Photo &&
            view.Phase == 0 && (view.SavedReturnMode == session.Modes.FreeRoam ||
                _returnOrigin is { } origin && origin.Mode == session.Modes.FreeRoam &&
                origin.Photo is { } tracked && tracked.SameScene(view));
        if (fromFreeRoam || fromPhoto)
            _autoFollow = new(session.Identity, view.Root, view.Table, normal.Current);
    }

    private void RememberNormalView(IMaxDetailRenderSession session, RenderModeState state, MaxDetailSceneState? scene)
    {
        if (_normalView is { } prior && (prior.Identity != session.Identity ||
            scene is { Root: not 0, Table: not 0 } active && (prior.Root != active.Root || prior.Table != active.Table)))
            _normalView = null;
        if (state.Pending != 0 || state.Option != 0 || scene is not { Root: not 0, Table: not 0 } view) return;
        // These baselines come from independently verified UI scene kinds,
        // rather than a previous-mode integer overwritten by Photo teardown.
        if (view.Kind == MaxDetailSceneKind.Empty && (state.Current == session.Modes.FreeRoam || state.Current == session.Modes.Detail))
            _normalView = new(session.Identity, view.Root, view.Table, session.Modes.FreeRoam);
        else if (view.Kind == MaxDetailSceneKind.Garage && session.Modes.Garage >= 0 &&
            (state.Current == session.Modes.Garage || state.Current == session.Modes.Detail))
            _normalView = new(session.Identity, view.Root, view.Table, session.Modes.Garage);
    }

    private int? KnownNormalReturn(RenderModeIdentity identity, MaxDetailSceneState photo) =>
        _normalView is { } normal && normal.Identity == identity && normal.Root == photo.Root && normal.Table == photo.Table
            ? normal.Mode : null;

    private bool DetailBaseline(IMaxDetailRenderSession session, RenderModeState state, MaxDetailSceneState? scene,
        out int baseline, out int returnMode)
    {
        baseline = returnMode = -1;
        if (!session.Modes.ProvidesDetail(state) || scene is not { Root: not 0, Table: not 0 } view) return false;
        if (view.Kind == MaxDetailSceneKind.Empty) { baseline = session.Modes.FreeRoam; return true; }
        if (view.Kind == MaxDetailSceneKind.Garage && session.Modes.Garage >= 0)
        { baseline = session.Modes.Garage; return true; }
        if (view.Kind != MaxDetailSceneKind.Photo || view.Phase != 0) return false;
        var saved = view.SavedReturnMode;
        if (saved == session.Modes.Detail) saved = KnownNormalReturn(session.Identity, view) ?? -1;
        if (saved != session.Modes.FreeRoam && (session.Modes.Garage < 0 || saved != session.Modes.Garage)) return false;
        baseline = session.Modes.Photo;
        returnMode = saved;
        return true;
    }

    private bool TakeControlOfDetail(IMaxDetailRenderSession session, RenderModeState state, MaxDetailSceneState? scene)
    {
        if (!DetailBaseline(session, state, scene, out var normal, out var returnMode)) return false;
        var view = scene!.Value;
        _owned = new(session.Identity, normal, 0, session.Modes.Detail, session.Modes.Detail, state.Previous, Scene: view);
        _requestedIdentity = session.Identity;
        _returnOrigin = view.Kind == MaxDetailSceneKind.Photo
            ? new(session.Identity, returnMode, 0, view, OwnsCache: view.SavedReturnMode == session.Modes.Detail)
            : new(session.Identity, normal, 0);
        return true;
    }

    // Explicit mutation work, separate from read-only status polling. Reuse the
    // same cache repair/restoration as RESET before capturing the new baseline.
    // Never carry a stale mode across process/UI-root changes or unknown views.
    internal MaxDetailResult? ContinueAcrossViews(Func<bool>? shouldYield = null)
    {
        lock (_gate)
        {
            if (_carDetail is not null) return ContinueCarDetail(shouldYield);
            if (_autoFollow is not { } follow || shouldYield?.Invoke() == true) return null;
            try
            {
                using var session = openSession(true);
                if (session is null) { ClearAutoFollow(); return null; }
                var state = session.ReadState();
                var scene = session.ReadScene();
                Observe(session, state, scene);
                if (_autoFollow is null || follow.Identity != session.Identity)
                { ClearAutoFollow(); return null; }
                if (scene is not { } view || view.Kind == MaxDetailSceneKind.Other)
                { _followCandidate = null; return null; }
                if (view.Root != follow.Root || view.Table != follow.Table)
                    return StopAutoFollow(follow, "The UI scene owner changed.");

                var next = view.Kind == MaxDetailSceneKind.Photo ? session.Modes.Photo :
                    view.Kind == MaxDetailSceneKind.Empty ? session.Modes.FreeRoam : -1;
                if (next >= 0 && next != follow.View) _sawFollowViewChange = true;
                if (state.Pending != 0 || state.Option != 0 || view.Kind == MaxDetailSceneKind.Photo && view.Phase != 0)
                { _followCandidate = null; return null; }
                if (view.Kind == MaxDetailSceneKind.Garage && state.Current == session.Modes.Garage)
                    return StopAutoFollow(follow, "Automatic continuation is limited to Free Roam and Photo Mode.");
                if (next < 0) { _followCandidate = null; return null; }

                // Even if Photo entry/exit replays full detail, run the same
                // cleanup as RESET once for the settled destination. That also
                // clears its cached return before we capture a fresh override.
                if (state.Current == session.Modes.Detail)
                {
                    if (!_sawFollowViewChange || !(_owned is { HistoryChanged: false, PublicationFailed: false } owned &&
                        owned.OriginalMode == next && owned.Matches(state) && owned.Scene is { } captured &&
                        captured.SameScene(view)))
                    { _followCandidate = null; return null; }
                }
                else if (state.Current != next || !_sawFollowViewChange)
                { _followCandidate = null; return null; }
                if (view.Kind == MaxDetailSceneKind.Photo && view.SavedReturnMode != session.Modes.FreeRoam &&
                    !(view.SavedReturnMode == session.Modes.Detail &&
                      _returnOrigin is { OwnsCache: true } origin && origin.Mode == session.Modes.FreeRoam &&
                      origin.Photo is { } tracked && tracked.SameScene(view)))
                    return StopAutoFollow(follow, "Photo Mode's normal return view could not be verified.");

                var now = _continuationClock();
                if (_followCandidate is not { } candidate || candidate.State != state || candidate.Scene != view || now < candidate.Since)
                { _followCandidate = new(state, view, now); return null; }
                if (now - candidate.Since < ContinuationSettleMilliseconds || shouldYield?.Invoke() == true)
                    return null;
                if (session.ReadState() != state || session.ReadScene() != view)
                { _followCandidate = null; return null; }

                var reset = RestoreCore();
                if (!reset.Success) return StopAutoFollow(follow, reset.Message);
                // A manual OFF/RESET or close waiting for this background work
                // gets priority. Keep intent only until that action can run.
                if (_autoFollow != follow) return null;
                _requestedIdentity = follow.Identity;
                if (shouldYield?.Invoke() == true) return null;
                var baseline = session.ReadState();
                var destination = session.ReadScene();
                if (session.Identity != follow.Identity || destination is not { } active || !active.SameScene(view) ||
                    active.Root != follow.Root || active.Table != follow.Table || baseline.Current != next ||
                    baseline.Pending != 0 || baseline.Option != 0 ||
                    active.Kind == MaxDetailSceneKind.Photo && (active.Phase != 0 || active.SavedReturnMode != session.Modes.FreeRoam))
                    return StopAutoFollow(follow, "The destination changed during automatic reset.");

                _owned = new(session.Identity, baseline.Current, baseline.Option, session.Modes.Detail,
                    session.Modes.Detail, baseline.Current, Scene: active);
                var enabled = PublishAndConfirm(session, baseline, session.Modes.Detail, 0);
                if (!enabled.Success) return StopAutoFollow(follow, enabled.Message);
                _autoFollow = follow with { View = next };
                _followCandidate = null;
                _sawFollowViewChange = false;
                return new(true, true, "MAX DETAIL resumed automatically in " +
                    (next == session.Modes.Photo ? "Photo Mode." : "Free Roam."));
            }
            catch (Exception error) { return StopAutoFollow(follow, error.GetBaseException().Message); }
        }
    }

    private MaxDetailResult StopAutoFollow(FollowIntent follow, string reason)
    {
        ClearAutoFollow();
        _requestedIdentity ??= follow.Identity;
        return new(false, _owned is not null,
            "MAX DETAIL automatic continuation stopped: " + reason + " Use OFF or RESET STATE to clear the tracked request.");
    }
}
