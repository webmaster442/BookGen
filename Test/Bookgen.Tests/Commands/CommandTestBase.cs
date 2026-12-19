//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using BookGen.Cli;
using BookGen.Lib;
using BookGen.Vfs;

using Microsoft.Extensions.Logging;

using Moq;

namespace Bookgen.Tests.Commands;

internal abstract class CommandTestBase<TCommand> where TCommand : ICommand
{
    protected readonly Mock<IWritableFileSystem> FileSystemMock = new Mock<IWritableFileSystem>(MockBehavior.Strict);
    protected readonly Mock<IValidationContext> ValidationContextMock = new Mock<IValidationContext>(MockBehavior.Strict);
    protected readonly Mock<ILogger> LoggerMock = new Mock<ILogger>(MockBehavior.Strict);
    protected readonly Mock<IAssetSource> AssetSourceMock = new Mock<IAssetSource>(MockBehavior.Strict);
    protected readonly Mock<ICommandRunnerProxy> CommandRunnerProxyMock = new Mock<ICommandRunnerProxy>(MockBehavior.Strict);
    protected readonly Mock<IFileSystemFactory> FilesystemFactoryMock = new Mock<IFileSystemFactory>(MockBehavior.Strict);
    protected readonly Mock<IRenderinteropSettingsResolver> ProgramPathResolverMock = new Mock<IRenderinteropSettingsResolver>(MockBehavior.Strict);

    protected ICommand Command { get; private set; }

    public const int TenSeconds = 10_000;

    [SetUp]
    public void Setup()
    {
        SetupMocks();
        Command = CreateSut();
    }

    [TearDown]
    public virtual void Teardown()
    {
        if (Command is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    protected abstract TCommand CreateSut();

    protected abstract void SetupMocks();
}
