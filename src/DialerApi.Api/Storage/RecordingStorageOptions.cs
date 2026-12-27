namespace DialerApi.Api.Storage;

public sealed class RecordingStorageOptions
{
    public const string SectionName = "RecordingStorage";
    public string RootPath { get; init; } = "Recordings";
    public long MaximumBytes { get; init; } = 52_428_800;
}
