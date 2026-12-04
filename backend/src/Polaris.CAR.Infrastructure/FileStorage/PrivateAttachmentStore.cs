using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Polaris.CAR.Application.Common;

namespace Polaris.CAR.Infrastructure.FileStorage;

internal sealed record StoredAttachment(string Key, string Name, string ContentType, string Hash, long Size);

internal sealed class PrivateAttachmentStore(IWebHostEnvironment environment, IConfiguration configuration, ILogger<PrivateAttachmentStore> logger)
{
    public const int MaximumBytes = 25 * 1024 * 1024;
    private string Root
    {
        get
        {
            var root = Path.GetFullPath(configuration["Attachments:Root"] ?? ".private-attachments", environment.ContentRootPath);
            var web = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
            var relative = Path.GetRelativePath(web, root);
            if (!Path.IsPathRooted(relative) && relative != ".." &&
                !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                throw new InvalidOperationException("Attachment storage must be outside the public web root.");
            return root;
        }
    }

    public async Task<StoredAttachment> WriteAsync(Stream input, string fileName, CancellationToken ct)
    {
        var name = Path.GetFileName(fileName.Replace('\\', '/')).Trim();
        if (name.Length is 0 or > 255 || name.Any(char.IsControl))
            throw Invalid("The file name is invalid.");
        var extension = Path.GetExtension(name).ToLowerInvariant();
        var media = extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg", ".png" => "image/png", ".heic" => "image/heic",
            ".pdf" => "application/pdf", ".txt" => "text/plain", ".csv" => "text/csv",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            _ => throw Invalid("This file extension is not supported.")
        };

        Directory.CreateDirectory(Root);
        var key = Guid.NewGuid().ToString("N");
        try
        {
            await using var output = new FileStream(PathFor(key), FileMode.CreateNew, FileAccess.ReadWrite,
                FileShare.None, 64 * 1024, FileOptions.Asynchronous);
            var buffer = new byte[64 * 1024];
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            int count;
            while ((count = await input.ReadAsync(buffer, ct)) > 0)
            {
                if (output.Length + count > MaximumBytes) throw Invalid("Files must be 25 MiB or smaller.");
                hash.AppendData(buffer, 0, count);
                await output.WriteAsync(buffer.AsMemory(0, count), ct);
            }
            if (output.Length == 0 || !Matches(output, extension))
                throw Invalid("The file content does not match the selected file type.");
            return new(key, name, media, Convert.ToHexString(hash.GetHashAndReset()), output.Length);
        }
        catch
        {
            TryDelete(key);
            throw;
        }
    }

    public Stream Open(string key)
    {
        try { return File.Open(PathFor(key), FileMode.Open, FileAccess.Read, FileShare.Read); }
        catch (FileNotFoundException) { throw new CarOperationException(CarFailure.Missing, "Attachment file is unavailable."); }
        catch (DirectoryNotFoundException) { throw new CarOperationException(CarFailure.Missing, "Attachment file is unavailable."); }
    }

    public void TryDelete(string key)
    {
        try { File.Delete(PathFor(key)); }
        catch (IOException exception) { logger.LogWarning(exception, "Could not remove uncommitted attachment {StorageKey}", key); }
        catch (UnauthorizedAccessException exception) { logger.LogWarning(exception, "Could not remove uncommitted attachment {StorageKey}", key); }
    }

    private string PathFor(string key)
    {
        if (!Guid.TryParseExact(key, "N", out var id)) throw new InvalidDataException("Invalid attachment storage key.");
        return Path.Combine(Root, id.ToString("N"));
    }

    private static bool Matches(Stream stream, string extension)
    {
        stream.Position = 0;
        Span<byte> header = stackalloc byte[32];
        var size = stream.ReadAtLeast(header, header.Length, false);
        stream.Position = 0;
        var prefix = header[..size];
        return extension switch
        {
            ".jpg" or ".jpeg" => prefix.StartsWith(new byte[] { 255, 216, 255 }),
            ".png" => prefix.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".pdf" => prefix.StartsWith("%PDF-"u8),
            ".heic" => size >= 16 && prefix[4..8].SequenceEqual("ftyp"u8) &&
                (prefix[8..12].SequenceEqual("heic"u8) || prefix[8..12].SequenceEqual("heix"u8) ||
                 prefix[16..].IndexOf("heic"u8) >= 0 || prefix[16..].IndexOf("heix"u8) >= 0),
            ".txt" or ".csv" => IsText(stream),
            ".docx" => IsOffice(stream, "word/document.xml", "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"),
            ".xlsx" => IsOffice(stream, "xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"),
            ".pptx" => IsOffice(stream, "ppt/presentation.xml", "application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml"),
            _ => false
        };
    }

    private static bool IsText(Stream stream)
    {
        try
        {
            using var reader = new StreamReader(stream, new UTF8Encoding(false, true), false, leaveOpen: true);
            var buffer = new char[4096];
            int read;
            while ((read = reader.Read(buffer)) > 0)
                for (var index = 0; index < read; index++)
                    if (char.IsControl(buffer[index]) && buffer[index] is not ('\r' or '\n' or '\t')) return false;
            return true;
        }
        catch (DecoderFallbackException) { return false; }
    }

    private static bool IsOffice(Stream stream, string part, string mediaType)
    {
        try
        {
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            if (zip.GetEntry(part) is null || zip.GetEntry("[Content_Types].xml") is not { Length: <= 131072 } types)
                return false;
            if (zip.Entries.Any(entry => entry.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase)))
                return false;
            using var xml = XmlReader.Create(types.Open(), new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
                MaxCharactersInDocument = 131072, CloseInput = true
            });
            while (xml.Read())
                if (xml.NodeType == XmlNodeType.Element && xml.LocalName == "Override" &&
                    xml.NamespaceURI == "http://schemas.openxmlformats.org/package/2006/content-types" &&
                    xml.GetAttribute("PartName") == "/" + part && xml.GetAttribute("ContentType") == mediaType) return true;
            return false;
        }
        catch (InvalidDataException) { return false; }
        catch (XmlException) { return false; }
    }

    private static CarOperationException Invalid(string message) => new(CarFailure.Invalid, message);
}
