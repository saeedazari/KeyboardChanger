using System;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace KeyboardChanger.Desktop.Settings;

/// <summary>
/// The per-user Run key. No elevation and no service: the application starts with the session
/// that installed it, exactly like the setting says.
/// </summary>
public static class AutoStartManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "KeyboardChanger";

    public static bool TryApply(bool enabled, out string? error)
    {
        error = null;

        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
            if (key is null)
            {
                error = "The current-user Run key is not available.";
                return false;
            }

            if (!enabled)
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
                return true;
            }

            string? command = CommandLine();
            if (command is null)
            {
                error = "The executable path could not be determined, so start-up was not registered.";
                return false;
            }

            key.SetValue(ValueName, command);
            return true;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException
            or IOException
            or SecurityException
            or InvalidOperationException)
        {
            error = $"Could not update the Windows start-up entry: {exception.Message}";
            return false;
        }
    }

    private static string? CommandLine()
    {
        string? executable = Environment.ProcessPath;
        if (string.IsNullOrEmpty(executable))
        {
            return null;
        }

        // `dotnet run`/`dotnet KeyboardChanger.dll` needs the entry assembly in the command line too.
        if (string.Equals(
            Path.GetFileNameWithoutExtension(executable),
            "dotnet",
            StringComparison.OrdinalIgnoreCase))
        {
            // Assembly.Location is empty in a single-file build, so the path is composed from the
            // application directory instead; this branch is only reached for the `dotnet` host.
            string assembly = Path.Combine(
                AppContext.BaseDirectory,
                typeof(AutoStartManager).Assembly.GetName().Name + ".dll");

            return File.Exists(assembly) ? Quote(executable) + " " + Quote(assembly) : null;
        }

        return Quote(executable);
    }

    private static string Quote(string path) => "\"" + path + "\"";
}
