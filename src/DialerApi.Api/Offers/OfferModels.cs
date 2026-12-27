namespace DialerApi.Api.Offers;

public sealed record OfferRecord(
    int Id, string OfferType, string Title, string ContentMode, string? ContentJson,
    string? OriginalFileName, string? StoredFileName, string? ContentType, long? FileSize,
    DateTime FromDate, DateTime ToDate, DateTime CreatedAt, DateTime UpdatedAt)
{
    public IReadOnlyList<StoredOfferFile> Files { get; init; } = [];
}

public sealed record OfferPage(long Total, IReadOnlyList<OfferRecord> Rows);

public sealed record StoredOfferFile(string OriginalName, string StoredName, string Mime, long Size);

public sealed record OfferWrite(
    string OfferType, string Title, string ContentMode, string? ContentJson,
    StoredOfferFile? File, DateTime FromDate, DateTime ToDate);

public interface IOffersRepository
{
    Task<IReadOnlyList<OfferRecord>> ListLoginAnnouncementsAsync(DateOnly activeOn,
        CancellationToken cancellationToken);
    Task<OfferPage> ListAsync(int page, int pageSize, string? offerType, string? escapedSearch,
        DateOnly? activeOn, CancellationToken cancellationToken);
    Task<OfferRecord?> FindAsync(int id, DateOnly? activeOn, CancellationToken cancellationToken);
    Task<int> CreateAsync(OfferWrite offer, int employeeKey, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(int id, OfferWrite offer, int employeeKey, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
