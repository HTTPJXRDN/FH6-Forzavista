namespace ForzavistaFreeRoam;

public partial class MainWindow
{
    private NativeDriverStatus _driverStatus = new(false, true, "Driver visibility not ready");

    private async Task DriverVisibilityAsync()
    {
        if (!await TryEnterActionAsync("toggledriver")) return;
        DriverButton.IsEnabled = false;
        try
        {
            _driverStatus = await Task.Run(NativeCarControl.ToggleDriverVisibility);
            RefreshDriverLabel();
            SetControlsStatus(_driverStatus.Message, Good);
        }
        catch (Exception error)
        {
            SessionLog.Write("driver_visibility_action_error", error.ToString(), "toggledriver",
                _sessionProcessId, _sessionCarToken, _sessionComponent);
            SetControlsStatus(error.GetBaseException().Message, Warn);
        }
        finally
        {
            _actionGate.Release();
            DriverButton.IsEnabled = !_closing && _driverStatus.Available;
            await PollStatusAsync();
        }
    }

    private void RefreshDriverLabel()
    {
        DriverButton.Style = (System.Windows.Style)FindResource(
            _driverStatus.Available && !_driverStatus.Visible ? "PinkFilled" : "GhostButton");
        DriverButton.ToolTip = _driverStatus.Message;
        RefreshLabel("toggledriver");
    }
}
