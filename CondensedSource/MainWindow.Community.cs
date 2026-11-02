using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace ForzavistaFreeRoam;

public partial class MainWindow
{
    private bool _communityBusy, _installUpdateOnClose;
    private PublishedRelease? _availableUpdate;
    private PreparedAppUpdate? _preparedUpdate;
    private Version? _preparedUpdateVersion;
    private string? _installedModTool;
    private readonly CancellationTokenSource _communityCancellation = new();

    private void UpdateNotice(string message, bool warning = false)
    {
        if (_closing) return;
        UpdateNoticeBorder.Visibility = Visibility.Visible;
        UpdateStatusText.Visibility = Visibility.Visible;
        UpdateStatusText.Text = message;
        UpdateStatusText.Foreground = warning ? Warn : Dim;
    }
    private void CommunityBusy(bool value)
    {
        _communityBusy = value;
        CheckUpdatesButton.IsEnabled = !_closing && !value;
        UpdateActionButton.IsEnabled = !_closing && !value;
        InstallModToolButton.IsEnabled = !_closing && !value;
    }
    private async void CheckUpdates_Click(object sender, RoutedEventArgs e)
    {
        if (_closing || _communityBusy) return;
        CommunityBusy(true); CheckUpdatesButton.Content = "Checking…";
        try
        {
            UpdateNotice("Checking GitHub for a published Forzavista update…");
            var release = await ReleaseCatalog.CheckAsync(ReleaseProduct.Forzavista, _communityCancellation.Token);
            if (_closing) return;
            if (_preparedUpdateVersion != release.Version) { _preparedUpdate = null; _preparedUpdateVersion = null; }
            _availableUpdate = release.Version > ReleaseCatalog.Installed ? release : null;
            UpdateActionButton.Visibility = _availableUpdate is null ? Visibility.Collapsed : Visibility.Visible;
            UpdateActionButton.Content = _preparedUpdate is null ? "DOWNLOAD UPDATE" : "RESTART & INSTALL";
            UpdateNotice(_availableUpdate is null ? "You’re up to date — v" + ReleaseCatalog.Display(ReleaseCatalog.Installed) + "." :
                "Forzavista v" + ReleaseCatalog.Display(release.Version) + " is available." + (release.Asset is null ? " Download it from the Releases page." : " Download it here, then restart to install."));
            if (release.Asset is null && _availableUpdate is not null) UpdateActionButton.Content = "OPEN RELEASES";
        }
        catch (OperationCanceledException) when (_closing) { }
        catch (Exception error) { UpdateNotice("Couldn’t check for updates. Please try again later.", true); SessionLog.Write("update_check_error", error.ToString()); }
        finally { CheckUpdatesButton.Content = "Check for updates"; CommunityBusy(false); }
    }
    private async void UpdateAction_Click(object sender, RoutedEventArgs e)
    {
        if (_closing || _communityBusy || _availableUpdate is null) return;
        if (_preparedUpdate is not null)
        {
            _installUpdateOnClose = true;
            Close(); // WindowClosing restores all tracked game state before starting the installer.
            return;
        }
        if (_availableUpdate.Asset is null) { OpenCommunityLink(ReleaseProduct.Forzavista.ReleasePage); return; }
        CommunityBusy(true);
        try
        {
            var release = _availableUpdate;
            var progress = new Progress<int>(value => UpdateNotice($"Downloading Forzavista update… {value}%"));
            string file = await ReleaseInstaller.DownloadAsync(release, progress, _communityCancellation.Token);
            _preparedUpdate = await Task.Run(() => ReleaseInstaller.PrepareUpdate(file, release, Environment.ProcessPath ?? ""));
            _preparedUpdateVersion = release.Version;
            if (_closing) return;
            UpdateActionButton.Content = "RESTART & INSTALL";
            UpdateNotice("Update verified. Restart & install will restore your game controls, replace this EXE, and reopen Forzavista. A backup is kept.");
        }
        catch (OperationCanceledException) when (_closing) { }
        catch (Exception error) { UpdateNotice("Couldn’t prepare the update. Your current EXE is unchanged. " + error.GetBaseException().Message, true); SessionLog.Write("update_prepare_error", error.ToString()); }
        finally { CommunityBusy(false); }
    }
    private void Discord_Click(object sender, RoutedEventArgs e) => OpenCommunityLink("https://discord.gg/forzamods");
    private void OpenCommunityLink(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception error) { UpdateNotice("Couldn’t open the link: " + error.Message, true); }
    }
    private async void InstallModTool_Click(object sender, RoutedEventArgs e)
    {
        if (_closing || _communityBusy) return;
        if (_installedModTool is not null)
        {
            try { Process.Start(new ProcessStartInfo(_installedModTool) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(_installedModTool)! }); }
            catch (Exception error) { UpdateNotice("Couldn’t start Forza Mod Tool: " + error.Message, true); }
            return;
        }
        CommunityBusy(true);
        try
        {
            UpdateNotice("Checking the published Forza Mod Tool package…");
            var release = await ReleaseCatalog.CheckAsync(ReleaseProduct.ModTool, _communityCancellation.Token);
            if (_closing) return;
            if (release.Asset is null) { UpdateNotice("No verified install package is available. Opening the Mod Tool Releases page.", true); OpenCommunityLink(ReleaseProduct.ModTool.ReleasePage); return; }
            var picker = new OpenFolderDialog { Title = "Choose where to create the ForzaModTool folder", Multiselect = false };
            if (picker.ShowDialog(this) != true) { UpdateNotice("Forza Mod Tool installation cancelled."); return; }
            var destination = Path.Combine(picker.FolderName, "ForzaModTool");
            if (MessageBox.Show(this, $"Install Forza Mod Tool v{ReleaseCatalog.Display(release.Version)}?\n\nLocation:\n{destination}\n\nDownload: {release.Asset.Size / 1048576d:0.0} MB\nExisting installations will not be overwritten.",
                    "Install Forza Mod Tool", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            { UpdateNotice("Forza Mod Tool installation cancelled."); return; }
            if (Directory.Exists(destination) && Directory.EnumerateFileSystemEntries(destination).Any()) throw new IOException("That ForzaModTool folder is already in use. Choose another parent folder, or update through the installed tool.");
            var progress = new Progress<int>(value => UpdateNotice($"Downloading Forza Mod Tool… {value}%"));
            string archive = await ReleaseInstaller.DownloadAsync(release, progress, _communityCancellation.Token);
            UpdateNotice("Verifying and installing Forza Mod Tool…");
            _installedModTool = await Task.Run(() => ReleaseInstaller.InstallModArchive(archive, destination, release.Version));
            if (_closing) return;
            InstallModToolButton.ToolTip = "Open Forza Mod Tool";
            System.Windows.Automation.AutomationProperties.SetName(InstallModToolButton, "Open Forza Mod Tool");
            UpdateNotice("Forza Mod Tool installed at " + destination + ". Click Open Forza Mod Tool to launch it.");
        }
        catch (OperationCanceledException) when (_closing) { }
        catch (Exception error) { UpdateNotice("Forza Mod Tool was not installed. " + error.GetBaseException().Message, true); SessionLog.Write("mod_tool_install_error", error.ToString()); }
        finally { CommunityBusy(false); }
    }
    private bool StartPendingUpdate()
    {
        if (!_installUpdateOnClose) return true;
        try
        {
            ReleaseInstaller.StartHelper(_preparedUpdate ?? throw new InvalidOperationException("No update is prepared."));
            return true;
        }
        catch (Exception error)
        {
            _installUpdateOnClose = false;
            SessionLog.Write("update_launch_error", error.ToString());
            return false;
        }
    }
}
