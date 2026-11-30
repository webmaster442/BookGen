//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Diagnostics;

using BookGen;
using BookGen.Cli;
using BookGen.Cli.CrashReporting;
using BookGen.Cli.Dotenv;
using BookGen.Commands;
using BookGen.GlobalOptionParsers;
using BookGen.Infrastructure;
using BookGen.Infrastructure.Loging;
using BookGen.Lib;
using BookGen.Lib.Cache;
using BookGen.Shell.Shared.Loging;
using BookGen.Vfs;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Spectre.Console;

ProgramInfo info = new();

var debugLogProvider = new DebugLoggerProvider(30);
var crashDumpGenerator = new CrashDumpGenerator("BookGen");

using ILoggerFactory factory = LoggerFactory
    .Create(builder =>
    {
        builder.ClearProviders();
        builder.AddProvider(debugLogProvider);
        if (info.JsonLogging)
        {
            builder.AddJsonConsole();
        }
        else
        {
            builder.AddProvider(new ConsoleLogProvider());
            builder.AddFilter<ConsoleLogProvider>(level => level >= info.LogLevel);
        }
        if (info.LogToFile)
        {
            builder.AddProvider(new FileLoggerProvider());
            builder.AddFilter<ConsoleLogProvider>(level => level >= info.LogLevel);
        }
    });

ILogger logger = factory.CreateLogger("Bookgen");
CommandRunnerProxy runnerProxy = new();
DotEnvSettings settings = new();

string defaultEnvFile = Path.Combine(AppContext.BaseDirectory, "BookGen.env");

if (File.Exists(defaultEnvFile))
{
    try
    {
        using StreamReader reader = File.OpenText(defaultEnvFile);
        DotEnvSettings loaded = DotEnvParser.Parse(reader, StringComparer.Ordinal);
        settings.Merge(loaded);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to load default env-file '{defaultEnvFile}'.", defaultEnvFile);
        Environment.Exit(ExitCodes.GeneralError);
    }
}

var ioc = new ServiceCollection();
ioc.AddMemoryCache();
ioc.AddSingleton(logger);
ioc.AddSingleton(info);
ioc.AddSingleton(settings);
ioc.AddSingleton<ICache>(new Cache(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "bookgen.cache")));
ioc.AddSingleton<ICommandRunnerProxy>(runnerProxy);
ioc.AddSingleton<IDynamicDocumentGenerator, DynamicDocumentGenerator>();
ioc.AddSingleton<IAssetSource>(ZipAssetSoruce.DefaultAssets());
ioc.AddSingleton<IFileSystemFactory, FileSystemFactory>();
ioc.AddTransient<IWritableFileSystem, FileSystem>();
ioc.AddTransient<IReadOnlyFileSystem, FileSystem>();
ioc.AddTransient<IApiClient, ApiClient>();
ioc.AddTransient<IProgramPathResolver, ProgramPathResolver>();
ioc.AddKeyedSingleton<IAssetSource>("dictionaries", (provider, key) =>
{
    var dictionaries = Path.Combine(AppContext.BaseDirectory, "dictionaries.zip");
    if (File.Exists(dictionaries))
    {
        return new ZipAssetSoruce(dictionaries);
    }
    return new EmptyAssetSource();
});

using ServiceProvider provider = ioc.BuildServiceProvider();

using CommandRunner runner = new(provider, new CommandHelpProvider(), logger, new CommandRunnerSettings
{
    UnknownCommandCodeAndMessage = (-1, "Unknown command"),
    BadParametersExitCode = 2,
    ExcptionExitCode = -1,
    PlatformNotSupportedExitCode = 4,
    EnableUtf8Output = true,
    PrintHelpOnBadArgs = true,
    ProgramMetaData = ProgramMetaData.FromExecutingAssembly(),
})
{
    ExceptionHandlerDelegate = OnException,
    BeforeRunHook = OnBeforeRun
};

runner
    .AddGlobalOptionParser(new DotEnvFileParser(logger, settings))
    .AddGlobalOptionParser(new AttachDebuggerParser(logger))
    .AddGlobalOptionParser(new WaitDebuggerParser(logger))
    .AddGlobalOptionParser(new JsonLogParser(info))
    .AddGlobalOptionParser(new LogToFileParser(info))
    .AddGlobalOptionParser(new RuntimePrintingParser(info));

runner
    .AddDefaultCommand<DefaultCommand>()
    .AddCommandsFrom(typeof(DefaultCommand).Assembly, includeDefault: false);

runnerProxy.ConfigureWith(runner);

Stopwatch stopwatch = Stopwatch.StartNew();

int exitCode = await runner.Run(args);

stopwatch.Stop();

if (info.PrintRuntime)
    logger.LogInformation("Execution finished in {ElapsedMilliseconds} ms", stopwatch.ElapsedMilliseconds);

return exitCode;

Task OnBeforeRun(ArgumentsBase @base, IReadOnlyList<string> list)
{
    if (@base is IVerbosablityToggle toggle)
    {
#if DEBUG
        info.LogLevel = toggle.Verbose || Debugger.IsAttached ? LogLevel.Debug : LogLevel.Information;
#else
        info.LogLevel = toggle.Verbose ? LogLevel.Debug : LogLevel.Information;
#endif
    }
    return Task.CompletedTask;
}


void OnException(Exception exception)
{
    logger.LogCritical(exception, exception.Message);

    crashDumpGenerator
        .GenerateCrashDump(exception, debugLogProvider.GetEntries());

#if DEBUG
    AnsiConsole.WriteException(exception);
#endif
}
