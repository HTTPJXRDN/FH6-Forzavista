using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ForzavistaFreeRoam;

internal sealed record PreparedAppUpdate(string PlanPath, string HelperPath);

internal static class ReleaseInstaller
{
    internal sealed record UpdatePlan(int Format, string Target, string PreviousSha256, string PayloadSha256,
        string Version, int ProcessId, long ProcessStartUtcTicks);
    internal static string UpdateRoot => Path.GetFullPath(Path.Combine(Path.GetTempPath(), "Forzavista", "Updates"));
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromMinutes(10) };
    private static readonly HashSet<string> ModFiles = new(StringComparer.OrdinalIgnoreCase)
        { "FH6ModStudio.exe", "acl_compressor.exe", "forzatech_acl.dll", "NATIVE_RUNTIME.md", "XCOMPRESS-PROVENANCE.md", "SHA256.txt" };
    internal static string Hash(string file) { using var source = File.OpenRead(file); return Convert.ToHexString(SHA256.HashData(source)); }

    private static string NewSession()
    {
        var path = Path.Combine(UpdateRoot, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path); RejectLinks(path); return path;
    }
    internal static Task<string> DownloadAsync(PublishedRelease release, IProgress<int>? progress = null, CancellationToken cancellation = default) =>
        DownloadAsync(Client, release, progress, cancellation);
    internal static async Task<string> DownloadAsync(HttpClient client, PublishedRelease release, IProgress<int>? progress = null, CancellationToken cancellation = default)
    {
        var asset = release.Asset ?? throw new InvalidDataException("This release requires a manual download from GitHub.");
        var path = Path.Combine(NewSession(), "download" + release.Product.Extension);
        using var request = new HttpRequestMessage(HttpMethod.Get, asset.Url);
        request.Headers.UserAgent.ParseAdd("Forzavista/" + ReleaseCatalog.Display(ReleaseCatalog.Installed));
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength is { } length && length != asset.Size) throw new InvalidDataException("Download size differs from GitHub.");
        await using var source = await response.Content.ReadAsStreamAsync(cancellation).ConfigureAwait(false);
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer = new byte[81920]; long total = 0; int previous = -1;
        while (true)
        {
            var count = await source.ReadAsync(buffer, cancellation).ConfigureAwait(false);
            if (count == 0) break;
            total += count;
            if (total > asset.Size) throw new InvalidDataException("Download exceeds the declared release size.");
            hash.AppendData(buffer.AsSpan(0, count));
            await output.WriteAsync(buffer.AsMemory(0, count), cancellation).ConfigureAwait(false);
            int percent = (int)(total * 100 / asset.Size);
            if (percent != previous) { progress?.Report(percent); previous = percent; }
        }
        if (total != asset.Size || !Convert.ToHexString(hash.GetHashAndReset()).Equals(asset.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The download failed its size or SHA256 verification.");
        return path;
    }
    internal static PreparedAppUpdate PrepareUpdate(string downloaded, PublishedRelease release, string executable)
    {
        if (release.Product != ReleaseProduct.Forzavista || release.Version <= ReleaseCatalog.Installed || release.Asset is null)
            throw new InvalidDataException("This is not a newer Forzavista update.");
        executable = Path.GetFullPath(executable); RejectLinks(executable);
        if (!File.Exists(executable) || !Path.GetExtension(executable).Equals(".exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Start the packaged Forzavista EXE to install an update.");
        string session = Path.GetDirectoryName(Path.GetFullPath(downloaded))!; ValidateSession(session);
        if (!Path.GetFullPath(downloaded).Equals(Path.Combine(session, "download.exe"), StringComparison.OrdinalIgnoreCase) || Hash(downloaded) != release.Asset.Sha256)
            throw new InvalidDataException("The downloaded executable changed.");
        VerifyVersion(downloaded, release.Version);
        string payload = Path.Combine(session, "payload.exe"); File.Move(downloaded, payload);
        using var process = Process.GetCurrentProcess();
        var plan = new UpdatePlan(1, executable, Hash(executable), release.Asset.Sha256,
            ReleaseCatalog.Display(release.Version), process.Id, process.StartTime.ToUniversalTime().Ticks);
        string planPath = Path.Combine(session, "plan.json");
        File.WriteAllText(planPath, JsonSerializer.Serialize(plan));
        return new(planPath, payload);
    }
    internal static void StartHelper(PreparedAppUpdate update)
    {
        _ = ValidatePlan(update.PlanPath);
        var expected = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(update.PlanPath))!, "payload.exe");
        if (!Path.GetFullPath(update.HelperPath).Equals(expected, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Unexpected update helper.");
        var start = new ProcessStartInfo(expected) { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden, WorkingDirectory = Path.GetDirectoryName(expected)! };
        start.ArgumentList.Add("--apply-forzavista-update"); start.ArgumentList.Add(update.PlanPath);
        using var process = Process.Start(start) ?? throw new IOException("Update helper could not start.");
    }
    internal static int RunHelper(string planPath)
    {
        try
        {
            var plan = ValidatePlan(planPath);
            HelperProgress(planPath, "Helper started for " + plan.Version);
            if (!Version.TryParse(plan.Version, out var expected) || ReleaseCatalog.Installed != ReleaseCatalog.Normalize(expected)) throw new InvalidDataException("Update helper version differs.");
            try
            {
                using var process = Process.GetProcessById(plan.ProcessId);
                if (process.StartTime.ToUniversalTime().Ticks != plan.ProcessStartUtcTicks) throw new InvalidDataException("The old application process changed.");
                if (!process.WaitForExit(60_000)) throw new IOException("Forzavista did not finish closing; no update installed.");
            }
            catch (ArgumentException) { }
            HelperProgress(planPath, "Previous application exited");
            ApplyPrepared(planPath);
            HelperProgress(planPath, "Executable replacement verified");
            using var restarted = Process.Start(new ProcessStartInfo(plan.Target)
                { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(plan.Target)! })
                ?? throw new IOException("The updated Forzavista could not be restarted.");
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(planPath)!, "restart.json"),
                JsonSerializer.Serialize(new { ProcessId = restarted.Id, Executable = plan.Target, Version = plan.Version }));
            HelperProgress(planPath, "Restarted application " + restarted.Id);
            return 0;
        }
        catch (Exception error)
        {
            try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(planPath)!, "error.txt"), error.ToString()); } catch { }
            System.Windows.MessageBox.Show("The update could not be installed.\n\n" + error.Message + "\n\nUpdate files and backup:\n" + Path.GetDirectoryName(planPath),
                "Forzavista update", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            return 1;
        }
    }
    private static void HelperProgress(string planPath, string message)
    {
        File.AppendAllText(Path.Combine(Path.GetDirectoryName(planPath)!, "helper.log"),
            DateTime.UtcNow.ToString("O") + " " + message + Environment.NewLine);
    }
    internal static UpdatePlan ValidatePlan(string path)
    {
        path = Path.GetFullPath(path); string session = Path.GetDirectoryName(path)!; ValidateSession(session); RejectLinks(path);
        if (Path.GetFileName(path) != "plan.json" || new FileInfo(path).Length > 32_768) throw new InvalidDataException("Invalid update plan.");
        var plan = JsonSerializer.Deserialize<UpdatePlan>(File.ReadAllText(path)) ?? throw new InvalidDataException("Missing update plan.");
        if (plan.Format != 1 || !Path.IsPathFullyQualified(plan.Target) || !Path.GetExtension(plan.Target).Equals(".exe", StringComparison.OrdinalIgnoreCase) ||
            !ReleaseCatalog.TryVersion(ReleaseProduct.Forzavista, plan.Version, out var version) || plan.ProcessId <= 0 || plan.ProcessStartUtcTicks <= 0 ||
            !Regex.IsMatch(plan.PreviousSha256, "^[A-F0-9]{64}$") || !Regex.IsMatch(plan.PayloadSha256, "^[A-F0-9]{64}$"))
            throw new InvalidDataException("Invalid update plan fields.");
        RejectLinks(plan.Target);
        string payload = Path.Combine(session, "payload.exe"); RejectLinks(payload);
        if (Hash(payload) != plan.PayloadSha256) throw new InvalidDataException("Staged executable changed.");
        VerifyVersion(payload, version!);
        return plan;
    }
    internal static void ApplyPrepared(string planPath, Action<string, string>? replace = null)
    {
        var plan = ValidatePlan(planPath); string session = Path.GetDirectoryName(Path.GetFullPath(planPath))!;
        if (!File.Exists(plan.Target) || Hash(plan.Target) != plan.PreviousSha256) throw new IOException("Forzavista changed after download; update cancelled.");
        string backup = Path.Combine(session, "backup.exe"); File.Copy(plan.Target, backup, false);
        if (Hash(backup) != plan.PreviousSha256) throw new IOException("Backup verification failed.");
        replace ??= ReplaceFile;
        try
        {
            replace(Path.Combine(session, "payload.exe"), plan.Target);
            if (Hash(plan.Target) != plan.PayloadSha256) throw new IOException("Installed update verification failed.");
            File.WriteAllText(Path.Combine(session, "result.txt"), "Installed " + plan.Version);
        }
        catch (Exception error)
        {
            ReplaceFile(backup, plan.Target);
            if (Hash(plan.Target) != plan.PreviousSha256) throw new IOException("Restore the application from " + backup, error);
            throw new IOException("Update failed; previous executable restored. " + error.Message, error);
        }
    }
    private static void ReplaceFile(string source, string target)
    {
        string incoming = target + ".updating-" + Guid.NewGuid().ToString("N");
        File.Copy(source, incoming, false);
        try
        {
            for (int attempt = 0; ; attempt++)
            {
                try { File.Move(incoming, target, true); return; }
                catch (IOException) when (attempt < 20) { Thread.Sleep(150); }
            }
        }
        finally { if (File.Exists(incoming)) File.Delete(incoming); }
    }
    internal static bool AllowedModFile(string path) => ModFiles.Contains(path) || Regex.IsMatch(path, @"^licenses/[A-Za-z0-9][A-Za-z0-9._-]*$", RegexOptions.CultureInvariant);
    internal static string InstallModArchive(string archive, string target, Version version)
    {
        target = Path.GetFullPath(target); RejectLinks(target);
        var parent = Path.GetDirectoryName(target) ?? throw new InvalidDataException("Choose an application folder.");
        if (!Directory.Exists(parent) || File.Exists(target) || Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any())
            throw new IOException("Choose an empty destination. Existing Forza Mod Tool installations can update from their own menu.");
        string incoming = Path.Combine(parent, ".forzamodtool-install-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(incoming);
        using var zip = ZipFile.OpenRead(archive);
        if (zip.Entries.Count is < 1 or > 200) throw new InvalidDataException("Unexpected Mod Tool package layout.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase); long total = 0;
        foreach (var entry in zip.Entries)
        {
            if (entry.FullName == "licenses/" && entry.Length == 0) continue;
            if (!AllowedModFile(entry.FullName) || !names.Add(entry.FullName) || ((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000 ||
                entry.Length is < 0 or > 536_870_912 || (total += entry.Length) > 805_306_368)
                throw new InvalidDataException("Unsupported Mod Tool package file: " + entry.FullName);
        }
        if (!names.Contains("FH6ModStudio.exe")) throw new InvalidDataException("Mod Tool executable is missing.");
        foreach (var entry in zip.Entries.Where(e => e.FullName != "licenses/"))
        {
            var destination = SafeChild(incoming, entry.FullName); Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            using var input = entry.Open(); using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            var buffer = new byte[81920]; long written = 0;
            while (true)
            {
                int count = input.Read(buffer); if (count == 0) break;
                written += count; if (written > entry.Length) throw new InvalidDataException("Archive entry exceeds declared size.");
                output.Write(buffer, 0, count);
            }
            if (written != entry.Length) throw new InvalidDataException("Incomplete archive entry.");
        }
        var executable = Path.Combine(incoming, "FH6ModStudio.exe"); VerifyVersion(executable, version);
        RejectLinks(target);
        if (Directory.Exists(target)) Directory.Delete(target, false); // Only a still-empty user-selected application folder.
        Directory.Move(incoming, target);
        return Path.Combine(target, "FH6ModStudio.exe");
    }
    private static string SafeChild(string root, string relative)
    {
        var prefix = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(prefix, relative));
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Unsafe package path.");
        return path;
    }
    private static void VerifyVersion(string executable, Version version)
    {
        if (!Version.TryParse(FileVersionInfo.GetVersionInfo(executable).FileVersion, out var actual) || ReleaseCatalog.Normalize(actual) != ReleaseCatalog.Normalize(version))
            throw new InvalidDataException("Downloaded application version does not match its GitHub release.");
    }
    private static void ValidateSession(string session)
    {
        if (!Path.GetDirectoryName(session)!.Equals(UpdateRoot, StringComparison.OrdinalIgnoreCase) || !Guid.TryParseExact(Path.GetFileName(session), "N", out _))
            throw new InvalidDataException("Unexpected update staging folder.");
        RejectLinks(session);
    }
    internal static void RejectLinks(string path)
    {
        for (string? current = Path.GetFullPath(path); current is not null; current = Path.GetDirectoryName(current))
            if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Choose a folder without symbolic links or junctions.");
    }
}
