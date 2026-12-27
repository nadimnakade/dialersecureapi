using System.Text.Json;

namespace DialerApi.Api.Offers;

public static class OfferAttachmentMetadata
{
    public static IReadOnlyList<StoredOfferFile> Read(string? filesJson, StoredOfferFile? legacy)
    {
        if (!string.IsNullOrWhiteSpace(filesJson))
        {
            try
            {
                var files = JsonSerializer.Deserialize<List<StoredOfferFile>>(filesJson);
                if (files is { Count: > 0 and <= 10 })
                {
                    var valid = files.Where(file => !string.IsNullOrWhiteSpace(file.OriginalName)
                        && !string.IsNullOrWhiteSpace(file.StoredName) && file.Size > 0).ToArray();
                    if (valid.Length > 0) return valid;
                }
            }
            catch (JsonException) { /* Existing single-file rows remain readable. */ }
        }
        return legacy is null ? [] : [legacy];
    }
}
