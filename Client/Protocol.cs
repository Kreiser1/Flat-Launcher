namespace Client;

using System.IO;

using Microsoft.Win32;

internal static class Protocol
{
    private const string ProtocolName = "flatl";

    public static void Register()
    {
        string executor = Environment.ProcessPath
            ?? Path.Combine(AppContext.BaseDirectory, "Client.exe");

        using RegistryKey key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProtocolName}");
        key.SetValue("", "URL:Flat Launcher Protocol");
        key.SetValue("URL Protocol", "");
        
        using RegistryKey icon = key.CreateSubKey("DefaultIcon");
        icon.SetValue("", $"\"{executor}\",0");
        
        using RegistryKey command = key.CreateSubKey(@"shell\open\command");
        command.SetValue("", $"\"{executor}\" \"%1\"");
    }

    public static bool TryParse(string[] args, out Guid gameId, out string versionName)
    {
        gameId = Guid.Empty;
        versionName = string.Empty;

        string? argument = args.FirstOrDefault(arg => arg.StartsWith("flatl://", StringComparison.OrdinalIgnoreCase));
        
        if (argument is null || !Uri.TryCreate(argument, UriKind.Absolute, out Uri? uri) ||
            !uri.Scheme.Equals(ProtocolName, StringComparison.OrdinalIgnoreCase))
            return false;

        string path = uri.Host + uri.AbsolutePath;
        string[] parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length != 2 || !Guid.TryParse(parts[0], out gameId))
            return false;

        versionName = Uri.UnescapeDataString(parts[1]);

        return !string.IsNullOrWhiteSpace(versionName) && versionName != "." && versionName != "..";
    }
}
