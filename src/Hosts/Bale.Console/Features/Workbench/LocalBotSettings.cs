using Bale.Core;

namespace Bale.Cli;

public sealed partial class Workbench
{
    private static BaleSettings LoadLocalBotSettings(BaleSettings settings)
    {
        if (settings.Profile != "default" || settings is { BotToken: not null, StateKey: not null })
            return settings;
        var directory = FindLocalBotSettings();
        if (directory is null)
            return settings;
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BALE_STATE_DIR")))
            settings = settings with { DataDirectory = Path.Combine(directory, ".bale", settings.Profile) };
        foreach (var line in System.IO.File.ReadLines(Path.Combine(directory, ".env.local")))
        {
            var pair = line.Split('=', 2);
            if (pair is ["BALE_BOT_TOKEN", var token] && settings.BotToken is null)
                settings = settings with { BotToken = token.Trim() };
            else if (pair is ["BALE_STATE_KEY", var key] && settings.StateKey is null)
                settings = settings with { StateKey = key.Trim() };
        }
        return settings;
    }

    private static string? FindLocalBotSettings()
    {
        var current = Environment.CurrentDirectory;
        if (System.IO.File.Exists(Path.Combine(current, ".env.local")))
            return current;
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (System.IO.File.Exists(Path.Combine(directory.FullName, "BaleConsole.sln")) &&
                System.IO.File.Exists(Path.Combine(directory.FullName, ".env.local")))
                return directory.FullName;
        }
        return null;
    }
}
