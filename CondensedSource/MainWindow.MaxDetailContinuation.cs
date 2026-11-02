using System.Windows;
using System.Windows.Threading;

namespace ForzavistaFreeRoam;

public partial class MainWindow
{
    private readonly DispatcherTimer _maxDetailContinuationTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private bool _continuingMaxDetail, _maxDetailResuming;
    private bool _maxDetailCanToggleBuiltIn;

    private bool MaxDetailToggleRequestsOn() => !(_maxDetailRequested || _maxDetailOn || _maxDetailCanToggleBuiltIn);

    private async Task ContinueMaxDetailAsync()
    {
        if (_closing || _polling || _bindMode || _continuingMaxDetail || !_maxDetailRequested || _lightStatus.Fading) return;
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
        MaxDetailButton.Style = (Style)FindResource(_maxDetailOn || _maxDetailBuiltIn || _maxDetailResuming ? "PinkFilled" : "GhostButton");
        MaxDetailButton.ToolTip = status.Message;
        RefreshLabel("maxdetail");
    }
}
