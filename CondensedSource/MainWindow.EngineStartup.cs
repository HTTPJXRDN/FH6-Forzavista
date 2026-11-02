namespace ForzavistaFreeRoam;

public partial class MainWindow
{
    private readonly EngineStartupPolicy _engineStartup = new();

    // Called after a complete initial status refresh, outside the poll's read
    // phase. Startup shares the ordinary action gate and has no action backlog.
    private async Task StartEngineOnLaunchAsync(NativeControlStatus status)
    {
        if (!_engineStartup.Pending || _closing || _bindMode || _lightStatus.Fading ||
            !_actionGate.TryEnter()) return;
        var requested = false;
        try
        {
            var binding = _engineStartup.TakeRequest(status);
            if (binding is null) return;
            requested = true;
            _actionGeneration++;
            EngineButton.IsEnabled = false;
            SessionLog.Write("engine_startup_requested", "one-time default ON; exact captured player binding",
                "engine-startup", binding.ProcessId, binding.CarToken, binding.Component);
            _engineStatus = await Task.Run(() => NativeCarControl.EnsureEngineOn(binding));
            RefreshEngineLabel();
            SetControlsStatus(_engineStatus.Message, Good);
        }
        catch (Exception error)
        {
            // A failed/stale request is not retried by future polls. The native
            // action retains its normal restoration ownership if dispatch began.
            SessionLog.Write("engine_startup_error", error.ToString(), "engine-startup",
                _sessionProcessId, _sessionCarToken, _sessionComponent);
            SetControlsStatus("Engine startup: " + error.GetBaseException().Message, Warn);
        }
        finally
        {
            _actionGate.Release();
            EngineButton.IsEnabled = !_closing && _engineStatus.Available;
            if (requested) await PollStatusAsync();
        }
    }
}
