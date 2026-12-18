using System.Text.Json;

using Spectre.Console;

try
{
    Arguments arguments = Arguments.Parse(args);

    using FileStream componentsStream = File.OpenRead(Path.Combine(Environment.CurrentDirectory, "components.json"));

    Components? components = await JsonSerializer.DeserializeAsync(componentsStream, ComponentsContext.Default.Components);

    if (components is null)
    {
        return Exit(1, "Failed to deserialize components.json");
    }

    using var httpClient = new HttpClient();

    if (!arguments.MatchingPlatformOnly)
    {
        foreach (Platformindependent independentAction in components.PlatformIndependent)
        {
            switch (independentAction.Action)
            {
                case PlatformIntependentAction.Download:
                    await httpClient.DownloadFilesAsync(independentAction.Urls, independentAction.TargetFolder);
                    break;
                default:
                    return Exit(2, $"Unknown action: {independentAction.Action}");
            }
        }
    }

    foreach (Platformdependent dependentAction in components.PlatformDependent)
    {
        foreach (Assetdata assetData in dependentAction.AssetData)
        {
            switch (assetData.Action.Type)
            {
                case ActionType.Extract:
                    {
                        if (arguments.MatchingPlatformOnly)
                        {
                            if (assetData.Platform == GetCurrentPlatform())
                            {
                                await httpClient.ExtractAsync(assetData.Url, assetData.Checksum, assetData.Action.What, assetData.Action.Where);
                            }
                            else
                            {
                                AnsiConsole.MarkupLine($"[blue]Skipping {assetData.Url.EscapeMarkup()} for platform {assetData.Platform}[/]");
                                continue;
                            }
                        }
                        else
                        {
                            await httpClient.ExtractAsync(assetData.Url, assetData.Checksum, assetData.Action.What, assetData.Action.Where);
                        }
                    }
                    break;
                default:
                    return Exit(3, $"Unknown action type: {assetData.Action.Type}");
            }
        }
    }

    return 0;
}
catch (Exception ex)
{
    return Exit(99, $"An error occurred: {ex.Message}");
}

static int Exit(int exitCode, string message)
{
    AnsiConsole.MarkupLine($"[red]{message.EscapeMarkup()}[/]");
    return exitCode;
}

static Platform GetCurrentPlatform()
{
    if (OperatingSystem.IsWindows())
    {
        return Platform.WindowsX64;
    }
    else if (OperatingSystem.IsLinux())
    {
        return Platform.LinuxX64;
    }
    else
    {
        return Platform.Unknown;
    }
}
