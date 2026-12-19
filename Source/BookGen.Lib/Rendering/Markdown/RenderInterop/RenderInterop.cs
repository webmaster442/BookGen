//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Diagnostics;
using System.Globalization;
using System.Web;

using BookGen.Lib.Domain.IO.Configuration;
using BookGen.Lib.Rendering.Images;

using BookGen.Vfs;

using Microsoft.Extensions.Logging;

using SkiaSharp;

namespace BookGen.Lib.Rendering.Markdown.RenderInterop;

public sealed class RenderInterop : IRenderInterop
{
    private readonly IAssetSource _assetSource;
    private readonly IRenderinteropSettingsResolver _interopSettings;
    private readonly ILogger _logger;
    private readonly JavascriptEngine _javascriptEngine;
    private readonly HashSet<string> _loadedScripts;
    private bool _disposed;

    public RenderInterop(IAssetSource assetSource,
                         IRenderinteropSettingsResolver renderInteropSettings,
                         ILogger logger,
                         ImageConfig imageConfig)
    {
        _assetSource = assetSource;
        _interopSettings = renderInteropSettings;
        _logger = logger;
        ImageConfig = imageConfig;
        _javascriptEngine = new JavascriptEngine(assetSource);
        _loadedScripts = new HashSet<string>();
    }

    public ImageConfig ImageConfig { get; set; }


    public void Dispose()
    {
        _javascriptEngine.Dispose();
        _disposed = true;
    }

    private void LoadScriptIfNotLoaded(string scriptFile)
    {
        if (_loadedScripts.Contains(scriptFile))
        {
            return;
        }

        string script = _assetSource.GetAsset(scriptFile);
        _javascriptEngine.Execute(script);
        _loadedScripts.Add(scriptFile);
    }

    private static ImageType GetImateType(SvgRecodeOption recodeOption)
    {
        return recodeOption switch
        {
            SvgRecodeOption.AsPng => ImageType.Png,
            SvgRecodeOption.AsWebp => ImageType.Webp,
            SvgRecodeOption.Passtrough => ImageType.Svg,
            _ => throw new UnreachableException(),
        };
    }

    private static ImageResult EncodeSvg(string svgData, ImageConfig imageConfig)
    {
        if (imageConfig.SvgRecode == SvgRecodeOption.Passtrough)
        {
            return new ImageResult
            {
                Data = svgData,
                ImageType = ImageType.Svg,
                OriginalName = string.Empty,
            };
        }



        using SKData rendered = ImageUtils.RenderSvg(svgData,
                                                     imageConfig.ResizeWith,
                                                     imageConfig.ResizeHeight,
                                                     imageConfig.SvgRecode);

        return new ImageResult
        {
            Data = Convert.ToBase64String(rendered.AsSpan()),
            ImageType = GetImateType(imageConfig.SvgRecode),
            OriginalName = string.Empty
        };
    }

    private string RunBinaryAndCaptureStdOut(string binaryName, string arguments, string stdin)
    {
        if (!File.Exists(binaryName))
        {
            return ErrorSvg($"{binaryName} not found in bookgen folder");
        }

        if (OperatingSystem.IsLinux()
            || OperatingSystem.IsMacOS())
        {
            UnixFileMode permissions = File.GetUnixFileMode(binaryName);
            if (!permissions.HasFlag(UnixFileMode.UserExecute))
            {
                permissions |= UnixFileMode.UserExecute;
                File.SetUnixFileMode(binaryName, permissions);
            }
        }

        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = binaryName,
                Arguments = arguments,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();
        process.StandardInput.Write(stdin);
        process.StandardInput.Close();
        string output = process.StandardOutput.ReadToEnd();

        process.WaitForExit();

        return Validate(process.ExitCode, output, binaryName);
    }

    private string Validate(int exitCode, string output, string binaryName)
    {
        if (exitCode != 0)
        {
            _logger.LogError("{BinaryName} exited with code {ExitCode}", binaryName, exitCode);
            return ErrorSvg($"{binaryName} exited with code {exitCode}");
        }

        if (!output.Contains("<svg") || !output.Contains("</svg>"))
        {
            _logger.LogError("{BinaryName} did not return valid SVG output", binaryName);
            return ErrorSvg($"{binaryName} did not return valid SVG output");
        }
        else
        {
            return output;
        }
    }

    private static string ErrorSvg(string message)
    {
        return $$"""
            <?xml version="1.0" encoding="UTF-8" standalone="no"?>
            <svg
              width="187.98837mm"
              height="20.16725mm"
              viewBox="0 0 187.98837 20.16725"
              version="1.1"
              id="svg1"
              xmlns="http://www.w3.org/2000/svg"
              xmlns:svg="http://www.w3.org/2000/svg">
              <g id="layer1" transform="translate(-11.00753,-1.0563699)">
                <text
                  xml:space="preserve"
                  style="font-style:normal;font-variant:normal;font-weight:normal;font-stretch:normal;font-size:5.64444px;font-family:Arial;-inkscape-font-specification:Arial;text-align:center;writing-mode:lr-tb;direction:ltr;text-anchor:middle;fill:#ff0500;fill-opacity:1;stroke:#000000;stroke-width:0"
                  x="105.00688"
                  y="11.157382"
                  id="text1">
            	   <tspan
                     id="tspan1"
                     style="font-style:normal;font-variant:normal;font-weight:normal;font-stretch:normal;font-size:14.1111px;font-family:Arial;-inkscape-font-specification:Arial;fill:#ff0500;fill-opacity:1;stroke-width:0"
                     x="105.00688"
                     y="11.157382">Rendering Failed</tspan>
            		<tspan
                     style="font-style:normal;font-variant:normal;font-weight:normal;font-stretch:normal;font-size:4.23333px;font-family:Arial;-inkscape-font-specification:Arial;fill:#ff0500;fill-opacity:1;stroke-width:0"
                     x="105.00688"
                     y="21.169876"
                     id="tspan2">{{HttpUtility.HtmlEncode(message)}}</tspan>
            		 </text>
              </g>
            </svg>
            """;
    }


    public bool PreRenderCode { get; set; } = true;

    public string PrismSyntaxHighlight(string code, string language)
    {
        if (PreRenderCode)
        {
            ObjectDisposedException.ThrowIf(_disposed, nameof(RenderInterop));
            LoadScriptIfNotLoaded(BundledAssets.PrismJs);
            _javascriptEngine.SetVariable("code", code);
            return _javascriptEngine.ExecuteAndGetResult($"Prism.highlight(code, Prism.languages.{language}, '{language}');");
        }

        return HttpUtility.HtmlEncode(code);
    }

    public ImageResult RenderNomnoml(string nomnomlCode)
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(RenderInterop));
        LoadScriptIfNotLoaded(BundledAssets.GraphreJs);
        LoadScriptIfNotLoaded(BundledAssets.NomnomlJs);

        _javascriptEngine.SetVariable("nomnomlCode", nomnomlCode.Replace("\r\n", "\n"));

        string svg = _javascriptEngine.ExecuteAndGetResult("nomnoml.renderSvg(nomnomlCode)");
        return EncodeSvg(svg, ImageConfig);
    }

    public ImageResult RenderQrCode(string url)
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(RenderInterop));
        LoadScriptIfNotLoaded(BundledAssets.QrCodeJs);

        string cmd = $"new QRCode({{content: \"{url}\", padding: 2, color: \"#000000\"}}).svg();";
        string svg = _javascriptEngine.ExecuteAndGetResult(cmd);
        return EncodeSvg(svg, ImageConfig);
    }

    public ImageResult RenderLatex(string latex, double scale = 1.0)
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(RenderInterop));

        if (!_interopSettings.TryResolveRatex(out string? ratexPath))
        {
            _logger.LogError("Ratex binary not found");
            return EncodeSvg(ErrorSvg("Ratex binary not found"), ImageConfig);
        }

        string svg = RunBinaryAndCaptureStdOut(ratexPath, $"--stdout --dpr {scale.ToString(CultureInfo.InvariantCulture)}", latex);
        return EncodeSvg(svg, ImageConfig);

    }

    public ImageResult RenderMermaid(string mermaid)
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(RenderInterop));

        if (!_interopSettings.TryResolveMmdr(out string? mmmdrPath))
        {
            _logger.LogError("Mmmdr binary not found");
            return EncodeSvg(ErrorSvg("Mmmdr binary not found"), ImageConfig);
        }

        string svg = RunBinaryAndCaptureStdOut(mmmdrPath, "-e svg --nodeSpacing 60 --rankSpacing 80 -i -", mermaid);
        return EncodeSvg(svg, ImageConfig);
    }

    public ImageResult RenderPlantUml(string plantUml)
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(RenderInterop));

        PlantUmlSettings settings = _interopSettings.GetPlantUmlSettings();

        if (settings.UseServerRendering)
        {
            if (!_interopSettings.TryResolvePlantUmlClient(out string? client))
            {
                _logger.LogError("PlantUML client binary not found");
                return EncodeSvg(ErrorSvg("PlantUML client binary not found"), ImageConfig);
            }


            string method = settings.PlantUmlServerMethod == PlantUmlSettings.ServerMethod.POST ? " --post" : string.Empty;
            string args = $"--server \"{settings.PlantUmlServerPath}\"{method}";

            string svg = RunBinaryAndCaptureStdOut(client, args, plantUml);
            return EncodeSvg(svg, ImageConfig);

        }
        else
        {
            if (!_interopSettings.TryResolvePlantUml(out string? plantUmlPath))
            {
                _logger.LogError("PlantUML binary not found");
                return EncodeSvg(ErrorSvg("PlantUML binary not found"), ImageConfig);
            }

            string svg = RunBinaryAndCaptureStdOut(plantUmlPath, "--svg -pipe", plantUml);
            return EncodeSvg(svg, ImageConfig);
        }
    }
}
