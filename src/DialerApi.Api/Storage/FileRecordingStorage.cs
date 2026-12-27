using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace DialerApi.Api.Storage;

public sealed class FileRecordingStorage(IOptions<RecordingStorageOptions> options, IWebHostEnvironment environment) : IRecordingStorage
{
    private readonly RecordingStorageOptions _options = options.Value;

    public async Task<RecordingSaveResult> SaveAsync(int employeeKey, IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length is <= 0 || file.Length > 52_428_800 || file.Length > _options.MaximumBytes)
            throw new InvalidDataException("Recording size is invalid.");

        var root = Path.GetFullPath(Path.IsPathRooted(_options.RootPath)
            ? _options.RootPath
            : Path.Combine(environment.ContentRootPath, _options.RootPath));
        var employeeFolder = Path.Combine(root, employeeKey.ToString());
        Directory.CreateDirectory(employeeFolder);

        await using var input = file.OpenReadStream();
        using var sha = SHA256.Create();
        var hash = Convert.ToHexString(await sha.ComputeHashAsync(input, cancellationToken)).ToLowerInvariant();
        var finalPath = Path.Combine(employeeFolder, $"{hash}.mp3");
        if (File.Exists(finalPath)) return new RecordingSaveResult(finalPath, hash, true);

        input.Position = 0;
        var temporaryPath = finalPath + ".upload-" + Guid.NewGuid().ToString("N");
        try
        {
            await using (var output = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await input.CopyToAsync(output, cancellationToken);
            try { File.Move(temporaryPath, finalPath); }
            catch (IOException) when (File.Exists(finalPath))
            {
                File.Delete(temporaryPath);
                return new RecordingSaveResult(finalPath, hash, true);
            }
            return new RecordingSaveResult(finalPath, hash, false);
        }
        catch
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            throw;
        }
    }

    public Task DeleteAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }
}
