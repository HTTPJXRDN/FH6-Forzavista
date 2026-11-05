using System.Windows;
using System.Windows.Threading;

namespace ForzavistaFreeRoam;

public partial class MainWindow
{
    private readonly DispatcherTimer _maxDetailContinuationTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private bool _continuingMaxDetail, _maxDetailResuming;
    private bool _maxDetailCanToggleBuiltIn;
    private bool _maxDetailCameraAware;

    private bool MaxDetailToggleRequestsOn() => !(_maxDetailRequested || _maxDetailOn || _maxDetailCanToggleBuiltIn);

    private async Task ContinueMaxDetailAsync()
    {
        if (_closing || _polling || _continuingMaxDetail || !_maxDetailRequested ||
            ((_bindMode || _lightStatus.Fading) && !_maxDetailCameraAware)) return;
        if (!_actionGate.TryEnterBackground()) return;
        _continuingMaxDetail = true;
        try
        {
            var result = await Task.Run(() => NativeCarControl.ContinueMaxDetailAcrossViews(
                () => _closing || _actionGate.IsManualWaiting));
            if (result is null || _closing || _actionGate.IsManualWaiting) return;
            var status = await Task.Run(NativeCarControl.GetMaxDetailStatus);
            if (_closing || _actionGate.IsManualWaiting) return;
            ApplyMaxDetailStatus(status);
            SetControlsStatus(result.Message, result.Success ? Good : Warn);
        }
        catch (Exception error)
        {
            SessionLog.Write("max_detail_auto_continue_error", error.ToString());
            if (!_closing) SetControlsStatus(error.Message, Warn);
        }
        finally { _continuingMaxDetail = false; _actionGate.Release(); }
    }

    private void ApplyMaxDetailStatus(NativeMaxDetailStatus status)
    {
        _maxDetailOn = status.On;
        _maxDetailRequested = status.Requested;
        _maxDetailBuiltIn = status.BuiltIn;
        _maxDetailResuming = status.Resuming;
        _maxDetailCanToggleBuiltIn = status.CanToggleBuiltIn;
        _maxDetailAvailable = status.Available;
        _maxDetailCameraAware = status.CameraAware;
        MaxDetailHint.Text = status.CameraAware
            ? "Full car detail in chase and Photo Mode. Pauses in cockpit and other camera views, then resumes automatically. OFF, RESET STATE and closing restore the captured settings."
            : "Turn ON or OFF in either view. While ON, Free Roam ↔ Photo Mode changes clean up and resume automatically. OFF keeps normal detail; RESET STATE cancels the override.";
        _maxDetailContinuationTimer.Interval = TimeSpan.FromMilliseconds(status.CameraAware && status.Requested ? 120 : 250);
        MaxDetailButton.Style = (Style)FindResource(_maxDetailOn || _maxDetailBuiltIn || _maxDetailResuming ? "PinkFilled" : "GhostButton");
        MaxDetailButton.ToolTip = status.Message;
        RefreshLabel("maxdetail");
    }
}
