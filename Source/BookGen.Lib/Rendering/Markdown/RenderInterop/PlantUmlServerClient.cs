//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using System.Text;

namespace BookGen.Lib.Rendering.Markdown.RenderInterop;

internal sealed class PlantUmlServerClient
{
    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz-_";
    private readonly UTF8Encoding _withoutBom;
    private const int MaxLength = 2048;

    public PlantUmlServerClient()
    {
        _withoutBom = new UTF8Encoding(false);
    }

    public bool TryRenderSvg(string plantUml, [NotNullWhen(true)] out string? svg)
    {
        byte[] buffer = ArrayPool<byte>.Shared.Rent(MaxLength);
        try
        {
            byte[] input = _withoutBom.GetBytes(plantUml);
            if (DeflateEncoder.TryCompress(input, buffer, out int bytesWritten, quality: 9))
            {
                if (bytesWritten > MaxLength)
                {
                    svg = null;
                    return false;
                }
                var url = Encode(buffer, bytesWritten);
                return TryGetWebRequestResult(url, out svg);
            }
            else
            {
                svg = null;
                return false;
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }


    private static string Encode(byte[] buffer, int bytesWritten)
    {
        Span<byte> input = buffer.AsSpan(0, bytesWritten);
        var result = new StringBuilder();

        for (int i = 0; i < input.Length; i += 3)
        {
            int b1 = input[i];
            int b2 = i + 1 < input.Length ? input[i + 1] : 0;
            int b3 = i + 2 < input.Length ? input[i + 2] : 0;

            result.Append(Alphabet[b1 >> 2]);
            result.Append(Alphabet[((b1 & 0x03) << 4) | (b2 >> 4)]);
            result.Append(Alphabet[((b2 & 0x0F) << 2) | (b3 >> 6)]);
            result.Append(Alphabet[b3 & 0x3F]);
        }

        return result.ToString();
    }

    private static bool TryGetWebRequestResult(string url, out string? svg)
    {
        try
        {
            using var client = new HttpClient();
            HttpResponseMessage response = client.GetAsync($"https://www.plantuml.com/plantuml/svg/{url}").GetAwaiter().GetResult();
            response.EnsureSuccessStatusCode();
            svg = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            return true;
        }
        catch (Exception)
        {
            svg = null;
            return false;
        }
    }
}
