//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.ComponentModel;

using BookGen.Cli;
using BookGen.Cli.Annotations;
using BookGen.Lib;
using BookGen.Lib.Rendering.Images;
using BookGen.Lib.Rendering.Markdown.RenderInterop;
using BookGen.Vfs;

using Microsoft.Extensions.Logging;

namespace BookGen.Commands.Convert;

[CommandName("convert qrcode")]
[Description("Renders an url into a SVG QRCode image.")]
[ExitCode(ExitCodes.Success, "The command completed successfully.")]
internal sealed class QrCodeCommand : AsyncCommand<QrCodeCommand.Arguments>, IDisposable
{
    internal sealed class Arguments : ArgumentsBase
    {
        [Switch("o", "output", Required = true)]
        [Description("Output file.")]
        public string Output { get; set; }

        [Switch("d", "data", Required = true)]
        [Description("Url data to encode. Minimum 1 byte, Maximum 900 bytes")]
        public string Data { get; set; }

        public Arguments()
        {
            Output = string.Empty;
            Data = string.Empty;
        }

        public override ValidationResult Validate(IValidationContext context)
        {
            ValidationResult result = new();

            if (string.IsNullOrEmpty(Data))
                result.AddIssue("Data can't be empty");

            if (string.IsNullOrEmpty(Output))
                result.AddIssue("Output file must be specified");

            return result;
        }

        public override void ModifyAfterValidation()
        {
            Output = Path.ChangeExtension(Output, ".svg");
        }
    }


    private readonly ILogger _log;
    private readonly IWritableFileSystem _fileSystem;
    private readonly IAssetSource _assetSource;
    private readonly IRenderInterop _renderInteop;
    private readonly IRenderinteropSettingsResolver _programPathResolver;

    public QrCodeCommand(ILogger log, IWritableFileSystem fileSystem, IRenderinteropSettingsResolver programPathResolver, IAssetSource assetSource)
    {
        _log = log;
        _fileSystem = fileSystem;
        _programPathResolver = programPathResolver;
        _assetSource = assetSource;
        _renderInteop = IRenderInterop.CreateForSvg(_assetSource, _programPathResolver, _log);
    }

    public void Dispose()
    {
        _renderInteop.Dispose();
    }

    public override async Task<int> ExecuteAsync(Arguments arguments, IReadOnlyList<string> context, CancellationToken token)
    {
        ImageResult result = _renderInteop.RenderQrCode(arguments.Data);

        await _fileSystem.WriteAllTextAsync(arguments.Output, result.Data);

        return ExitCodes.Success;
    }
}
