using System.Formats.Tar;
using System.IO.Compression;

using Spectre.Console;

internal static class HttpClientExtensions
{
    public static async Task DownloadFilesAsync(this HttpClient httpClient, string[] urls, string destinationFolder)
    {
        Directory.CreateDirectory(destinationFolder);
        foreach (string url in urls)
        {
            AnsiConsole.MarkupLine($"[green]Downloading {url.EscapeMarkup()} to {destinationFolder.EscapeMarkup()}[/]");

            string fileName = Path.GetFileName(url);
            string destinationPath = Path.Combine(destinationFolder, fileName);
            using HttpResponseMessage response = await httpClient.GetAsync(url);

            response.EnsureSuccessStatusCode();

            await using Stream contentStream = await response.Content.ReadAsStreamAsync();
            await using FileStream fileStream = File.Create(destinationPath);
            await contentStream.CopyToAsync(fileStream);
        }
    }

    public static async Task ExtractAsync(this HttpClient httpClient, string url, string checksum, string what, string destination)
    {
        var type = Path.GetExtension(url).ToLowerInvariant();

        if (type != ".zip" && type != ".gz")
        {
            throw new NotSupportedException($"Unsupported archive type: {type}");
        }

        AnsiConsole.MarkupLine($"[yellow]Extracting {url.EscapeMarkup()} to {destination.EscapeMarkup()}[/]");

        string fileName = Path.GetFileName(url);
        string tempFilePath = Path.Combine(Path.GetTempPath(), fileName);

        try
        {

            using HttpResponseMessage response = await httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            await using (Stream contentStream = await response.Content.ReadAsStreamAsync())
            {
                await using (FileStream fileStream = File.Create(tempFilePath))
                {
                    await contentStream.CopyToAsync(fileStream);
                }
            }

            // Verify checksum
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            using (var fileStreamForChecksum = File.OpenRead(tempFilePath))
            {
                byte[] computedHash = sha256.ComputeHash(fileStreamForChecksum);
                string computedChecksum = BitConverter.ToString(computedHash).Replace("-", "").ToLowerInvariant();

                if (!string.Equals(computedChecksum, checksum, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Checksum mismatch for {url}. Expected: {checksum}, Computed: {computedChecksum}");
                }

                AnsiConsole.MarkupLine($"[green]Checksum verified for {url.EscapeMarkup()}[/]");

            }

            if (what == "*")
            {
                // Extract the archive
                if (url.ToLowerInvariant().EndsWith(".zip"))
                {
                    Directory.CreateDirectory(destination);
                    await ZipFile.ExtractToDirectoryAsync(tempFilePath, destination, overwriteFiles: true);
                }
                else if (url.ToLowerInvariant().EndsWith(".tar.gz"))
                {
                    Directory.CreateDirectory(destination);
                    using var gzipStream = new GZipStream(File.OpenRead(tempFilePath), CompressionMode.Decompress);
                    await TarFile.ExtractToDirectoryAsync(gzipStream, destination, overwriteFiles: true);
                }
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);

                // Extract specific files from the archive
                if (url.ToLowerInvariant().EndsWith(".zip"))
                {
                    using var zipArchive = ZipFile.OpenRead(tempFilePath);
                    foreach (var entry in zipArchive.Entries)
                    {
                        if (entry.FullName.EndsWith(what, StringComparison.OrdinalIgnoreCase))
                        {
                            entry.ExtractToFile(destination, overwrite: true);
                            break;
                        }
                    }
                }
                else if (url.ToLowerInvariant().EndsWith(".tar.gz"))
                {
                    using var gzipStream = new GZipStream(File.OpenRead(tempFilePath), CompressionMode.Decompress);
                    using var tarReader = new TarReader(gzipStream);
                    TarEntry? entry;
                    while ((entry = tarReader.GetNextEntry()) != null)
                    {
                        if (entry.Name.EndsWith(what, StringComparison.OrdinalIgnoreCase))
                        {
                            Stream entryStream = entry.DataStream
                                ?? throw new InvalidDataException($"Archive entry '{entry.Name}' has no data stream.");

                            using var fileStream = File.Create(destination);
                            await entryStream.CopyToAsync(fileStream);
                            break;
                        }
                    }
                }
            }
        }
        finally
        {
            // Clean up the temporary file
            if (File.Exists(tempFilePath))
            {
                File.Delete(tempFilePath);
            }
        }


    }
}
