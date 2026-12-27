using System.IO.Compression;

namespace DialerApi.Api.Offers;

public interface IOfferFileStorage
{
    Task<StoredOfferFile?> SaveAsync(IFormFile? file, CancellationToken cancellationToken);
    string? Resolve(string? storedName);
    void Delete(string? storedName);
}

public sealed class OfferFileStorage(
    IConfiguration configuration, IWebHostEnvironment environment, ILogger<OfferFileStorage> logger) : IOfferFileStorage
{
    public const long MaximumFileBytes = 20L * 1024 * 1024;

    private string Root
    {
        get
        {
            var configured = configuration["Offers:StoragePath"];
            var root = string.IsNullOrWhiteSpace(configured)
                ? Path.Combine(environment.ContentRootPath, "App_Data", "offers")
                : configured;
            return Path.GetFullPath(root);
        }
    }

    public async Task<StoredOfferFile?> SaveAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null) return null;
        if (file.Length is <= 0 or > MaximumFileBytes)
            throw new BadHttpRequestException("File must be between 1 byte and 20 MB.", 400);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var mime = extension switch
        {
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            _ => null
        };
        if (mime is null) throw new BadHttpRequestException("Only PDF, Word and Excel files are allowed.", 400);

        await using var input = file.OpenReadStream();
        using var bytes = new MemoryStream();
        await input.CopyToAsync(bytes, cancellationToken);
        if (bytes.Length is <= 0 or > MaximumFileBytes)
            throw new BadHttpRequestException("File must be between 1 byte and 20 MB.", 400);
        var data = bytes.ToArray();
        var pdf = extension == ".pdf" && data.AsSpan(0, Math.Min(1024, data.Length)).IndexOf("%PDF-"u8) >= 0;
        var ole = extension is ".doc" or ".xls"
            && data.AsSpan().StartsWith(new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 });
        var openXml = false;
        if (extension is ".docx" or ".xlsx")
        {
            try
            {
                using var zip = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
                openXml = zip.GetEntry("[Content_Types].xml") is not null
                    && zip.GetEntry(extension == ".docx" ? "word/document.xml" : "xl/workbook.xml") is not null;
            }
            catch (InvalidDataException) { /* invalid Office package */ }
        }
        if (!pdf && !ole && !openXml)
            throw new BadHttpRequestException("File content does not match its extension.", 400);

        var root = Root;
        Directory.CreateDirectory(root);
        var storedName = Guid.NewGuid().ToString("N") + extension;
        await File.WriteAllBytesAsync(Path.Combine(root, storedName), data, cancellationToken);
        var originalName = Path.GetFileName(file.FileName).Replace('\r', '_').Replace('\n', '_');
        if (originalName.Length > 255) originalName = originalName[..255];
        return new StoredOfferFile(originalName, storedName, mime, data.Length);
    }

    public string? Resolve(string? storedName)
    {
        if (string.IsNullOrWhiteSpace(storedName) || Path.GetFileName(storedName) != storedName
            || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(storedName), "N", out _)
            || Path.GetExtension(storedName).ToLowerInvariant() is not (".pdf" or ".doc" or ".docx" or ".xls" or ".xlsx"
                or ".csv" or ".txt" or ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp" or ".bmp"
                or ".tif" or ".tiff" or ".avif" or ".heic" or ".heif" or ".ico"))
            return null;
        return Path.Combine(Root, storedName);
    }

    public void Delete(string? storedName)
    {
        var path = Resolve(storedName);
        if (path is null) return;
        try { if (File.Exists(path)) File.Delete(path); }
        catch (IOException ex) { logger.LogWarning(ex, "Could not remove old offer attachment {StoredName}", storedName); }
        catch (UnauthorizedAccessException ex) { logger.LogWarning(ex, "Could not remove old offer attachment {StoredName}", storedName); }
    }
}
