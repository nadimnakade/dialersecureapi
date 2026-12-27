namespace DialerApi.Api.Storage;

public interface IRecordingStorage
{
    Task<RecordingSaveResult> SaveAsync(int employeeKey, IFormFile file, CancellationToken cancellationToken);
    Task DeleteAsync(string path, CancellationToken cancellationToken);
}

public sealed record RecordingSaveResult(string Path, string Hash, bool IsDuplicate);
