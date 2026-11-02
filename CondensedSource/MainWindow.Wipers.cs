using System.Windows;
using System.Windows.Threading;

namespace ForzavistaFreeRoam;

public partial class MainWindow
{
    private NativeWiperStatus _wiperStatus = new(false, false, false, "Wipers require a loaded supported car.");
    private int _wiperSpeed = WiperSpeedPolicy.Default;
    private bool _wipersInitialized, _updatingWipers;
    private readonly DispatcherTimer _wiperTimer = new(DispatcherPriority.Background)
        { Interval = TimeSpan.FromMilliseconds(50) };

    private void InitializeWipers()
    {
        WiperSpeedSlider.Value = WiperSpeedPolicy.Default;
        _wipersInitialized = true;
        _wiperTimer.Tick += async (_, _) => await UpdateWipersAsync();
        RefreshWiperControls();
    }
    private void WiperSpeed_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_wipersInitialized || _closing) return;
        _wiperSpeed = WiperSpeedPolicy.Level((int)Math.Round(e.NewValue));
        WiperSpeedText.Text = $"{_wiperSpeed} / 5 · {WiperSpeedPolicy.Name(_wiperSpeed)}";
        SessionLog.Write("wiper_speed_changed", $"level={_wiperSpeed}; applies at next sweep", "togglewipers");
    }
    private void RefreshWiperControls()
    {
        WiperButton.Style = (Style)FindResource(_wiperStatus.Manual ? "PinkFilled" : "GhostButton");
        WiperButton.ToolTip = _wiperStatus.Message;
        WiperSpeedSlider.IsEnabled = !_closing && !_bindMode && _wiperStatus.Available && !_wiperStatus.NeedsReset;
        WiperSpeedText.Text = $"{_wiperSpeed} / 5 · {WiperSpeedPolicy.Name(_wiperSpeed)}";
        RefreshLabel("togglewipers");
        if (!_closing && (_wiperStatus.Manual || _wiperStatus.Stopping) && !_wiperStatus.NeedsReset) _wiperTimer.Start();
        else _wiperTimer.Stop();
    }
    private async Task WipersAsync()
    {
        if (!await TryEnterActionAsync("togglewipers")) return;
        WiperButton.IsEnabled = false;
        try
        {
            int speed = _wiperSpeed;
            _wiperStatus = await Task.Run(() => NativeCarControl.ToggleWipers(speed));
            RefreshWiperControls();
            SetControlsStatus(_wiperStatus.Message, _wiperStatus.NeedsReset ? Warn : Good);
        }
        catch (Exception error)
        {
            SessionLog.Write("wiper_action_error", error.ToString(), "togglewipers",
                _sessionProcessId, _sessionCarToken, _sessionComponent);
            SetControlsStatus(error.GetBaseException().Message, Warn);
        }
        finally
        {
            _actionGate.Release();
            WiperButton.IsEnabled = !_closing && _wiperStatus.Available;
            await PollStatusAsync();
        }
    }
    private async Task UpdateWipersAsync()
    {
        if (_closing || _updatingWipers || !(_wiperStatus.Manual || _wiperStatus.Stopping) || _wiperStatus.NeedsReset ||
            !_actionGate.TryEnterBackground()) return;
        _updatingWipers = true;
        try
        {
            int speed = _wiperSpeed;
            var status = await Task.Run(() => NativeCarControl.TickWipers(speed));
            bool changed = status != _wiperStatus;
            _wiperStatus = status;
            if (!_closing && changed)
            {
                RefreshWiperControls();
                if (_wiperStatus.NeedsReset) SetControlsStatus(_wiperStatus.Message, Warn);
            }
        }
        catch (Exception error)
        {
            _wiperTimer.Stop();
            _wiperStatus = _wiperStatus with { Manual = false, NeedsReset = true, Message = "Wiper update stopped: " + error.GetBaseException().Message };
            SessionLog.Write("wiper_timer_error", error.ToString());
            if (!_closing) { RefreshWiperControls(); SetControlsStatus(_wiperStatus.Message, Warn); }
        }
        finally { _updatingWipers = false; _actionGate.Release(); }
    }
}
