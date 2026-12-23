using Microsoft.Win32;
using System.Reflection;

namespace DeepDesktopAI.Core;

public static class StartupManager
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "DeepDesktopAI";

    public static string GetLaunchCommand()
    {
        string processPath = Environment.ProcessPath ?? throw new InvalidOperationException("Cannot locate application executable.");
        if (Path.GetFileNameWithoutExtension(processPath).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        {
            string assemblyPath = Assembly.GetEntryAssembly()?.Location ?? throw new InvalidOperationException("Cannot locate application assembly.");
            return $"\"{processPath}\" \"{assemblyPath}\" --background";
        }
        return $"\"{processPath}\" --background";
    }

    public static void SetEnabled(bool enabled, string launchCommand)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true)
            ?? Registry.CurrentUser.CreateSubKey(RunKey, writable: true);
        if (enabled)
        {
            if (string.IsNullOrWhiteSpace(launchCommand))
                throw new InvalidOperationException("Cannot create the startup entry without a launch command.");
            key.SetValue(ValueName, launchCommand);
        }
        else key.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
