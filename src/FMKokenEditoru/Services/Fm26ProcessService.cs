using System.Diagnostics;

namespace FMKokenEditoru.Services;

public sealed record Fm26ProcessInfo(
    bool IsRunning,
    int? ProcessId,
    string ProcessName,
    string? ExecutablePath,
    string? FileVersion,
    string DetectedPlatform,
    string StatusText);

public static class Fm26ProcessService
{
    public static readonly string[] KnownProcessNames =
    [
        "fm26",
        "fm",
        "FootballManager26",
        "Football Manager 26"
    ];

    public static string InferPlatformFromPath(string? exePath)
    {
        if (string.IsNullOrWhiteSpace(exePath))
            return "Bilinmiyor";
        if (exePath.Contains("steamapps", StringComparison.OrdinalIgnoreCase))
            return "Steam";
        if (exePath.Contains("Epic Games", StringComparison.OrdinalIgnoreCase))
            return "Epic Games";
        if (exePath.Contains("XboxGames", StringComparison.OrdinalIgnoreCase) ||
            exePath.Contains("WindowsApps", StringComparison.OrdinalIgnoreCase))
            return "Game Pass";
        return "Bilinmiyor";
    }

    /// <summary>
    /// Safely checks whether an FM26 process is currently running (read-only inspection).
    /// </summary>
    public static Fm26ProcessInfo DetectRunningProcess()
    {
        foreach (var procName in KnownProcessNames)
        {
            Process[] matches;
            try
            {
                matches = Process.GetProcessesByName(procName);
            }
            catch
            {
                continue;
            }

            foreach (var proc in matches)
            {
                using (proc)
                {
                    try
                    {
                        var pid = proc.Id;
                        string? exePath = null;
                        string? version = null;
                        try
                        {
                            exePath = proc.MainModule?.FileName;
                            if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                            {
                                var exeDir = Path.GetDirectoryName(exePath);
                                var pluginDll = string.IsNullOrEmpty(exeDir)
                                    ? null
                                    : Path.Combine(exeDir, "fm_Data", "Plugins", "x86_64", "game_plugin.dll");
                                if (!string.IsNullOrEmpty(pluginDll) && File.Exists(pluginDll))
                                    version = FileVersionInfo.GetVersionInfo(pluginDll).ProductVersion;
                                else
                                    version = FileVersionInfo.GetVersionInfo(exePath).FileVersion;
                            }
                        }
                        catch
                        {
                            // Protected process (e.g., Game Pass / WindowsApps or elevated) - still report running PID.
                        }

                        var platform = InferPlatformFromPath(exePath);
                        var verLabel = string.IsNullOrWhiteSpace(version) ? "sürüm okunamadı" : $"v{version}";
                        return new Fm26ProcessInfo(
                            true,
                            pid,
                            proc.ProcessName,
                            exePath,
                            version,
                            platform,
                            $"FM26 açık · PID {pid} · {verLabel} ({platform})");
                    }
                    catch
                    {
                        // Process exited mid-inspection.
                    }
                }
            }
        }

        return new Fm26ProcessInfo(
            false,
            null,
            "",
            null,
            null,
            "Bilinmiyor",
            "FM26 çalışmıyor (kapalı)");
    }
}
