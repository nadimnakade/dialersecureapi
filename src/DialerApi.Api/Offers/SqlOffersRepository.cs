using System.Data;
using Microsoft.Data.SqlClient;

namespace DialerApi.Api.Offers;

public sealed class SqlOffersRepository(IConfiguration configuration) : IOffersRepository
{
    private string ConnectionString => configuration.GetConnectionString("DialerDatabase")
        ?? throw new InvalidOperationException("ConnectionStrings:DialerDatabase is not configured.");

    public async Task<IReadOnlyList<OfferRecord>> ListLoginAnnouncementsAsync(DateOnly activeOn,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT TOP (10) OFFER_ID, OFFER_TYPE, TITLE, CONTENT_MODE, CONTENT_JSON,
                   ORIGINAL_FILE_NAME, STORED_FILE_NAME, CONTENT_TYPE, FILE_SIZE, FILES_JSON,
                   FROM_DATE, TO_DATE, CREATED_AT, UPDATED_AT
            FROM dbo.TBL_CIP_OFFERS
            WHERE OFFER_TYPE = 'CONTEST' AND FROM_DATE <= @today AND TO_DATE > @today
            ORDER BY UPDATED_AT DESC, OFFER_ID DESC;";
        await using var connection = new SqlConnection(ConnectionString);
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 30 };
        AddToday(command, activeOn);
        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<OfferRecord>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(Map(reader, detail: true));
        return rows;
    }

    public async Task<OfferPage> ListAsync(int page, int pageSize, string? offerType, string? escapedSearch,
        DateOnly? activeOn, CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT COUNT_BIG(*) FROM dbo.TBL_CIP_OFFERS
            WHERE (@type IS NULL OR OFFER_TYPE = @type)
              AND (@search IS NULL OR TITLE LIKE @search ESCAPE '\')
              AND (@today IS NULL OR (FROM_DATE <= @today AND TO_DATE > @today));
            SELECT OFFER_ID, OFFER_TYPE, TITLE, CONTENT_MODE, ORIGINAL_FILE_NAME,
                   FROM_DATE, TO_DATE, CREATED_AT, UPDATED_AT
            FROM dbo.TBL_CIP_OFFERS
            WHERE (@type IS NULL OR OFFER_TYPE = @type)
              AND (@search IS NULL OR TITLE LIKE @search ESCAPE '\')
              AND (@today IS NULL OR (FROM_DATE <= @today AND TO_DATE > @today))
            ORDER BY FROM_DATE DESC, OFFER_ID DESC
            OFFSET @offset ROWS FETCH NEXT @take ROWS ONLY;";
        await using var connection = new SqlConnection(ConnectionString);
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 30 };
        command.Parameters.Add("@type", SqlDbType.VarChar, 10).Value = (object?)offerType ?? DBNull.Value;
        command.Parameters.Add("@search", SqlDbType.NVarChar, 400).Value = (object?)escapedSearch ?? DBNull.Value;
        AddToday(command, activeOn);
        command.Parameters.Add("@offset", SqlDbType.Int).Value = (page - 1) * pageSize;
        command.Parameters.Add("@take", SqlDbType.Int).Value = pageSize;
        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) throw new DataException("Offer count was not returned.");
        var total = reader.GetInt64(0);
        await reader.NextResultAsync(cancellationToken);
        var rows = new List<OfferRecord>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(Map(reader, detail: false));
        return new OfferPage(total, rows);
    }

    public async Task<OfferRecord?> FindAsync(int id, DateOnly? activeOn, CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT OFFER_ID, OFFER_TYPE, TITLE, CONTENT_MODE, CONTENT_JSON, ORIGINAL_FILE_NAME,
                   STORED_FILE_NAME, CONTENT_TYPE, FILE_SIZE, FILES_JSON, FROM_DATE, TO_DATE, CREATED_AT, UPDATED_AT
            FROM dbo.TBL_CIP_OFFERS
            WHERE OFFER_ID = @id AND (@today IS NULL OR (FROM_DATE <= @today AND TO_DATE > @today));";
        await using var connection = new SqlConnection(ConnectionString);
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 30 };
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
        AddToday(command, activeOn);
        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader, detail: true) : null;
    }

    public async Task<int> CreateAsync(OfferWrite offer, int employeeKey, CancellationToken cancellationToken)
    {
        const string sql = @"
            INSERT dbo.TBL_CIP_OFFERS (OFFER_TYPE, TITLE, CONTENT_MODE, CONTENT_JSON,
                ORIGINAL_FILE_NAME, STORED_FILE_NAME, CONTENT_TYPE, FILE_SIZE,
                FROM_DATE, TO_DATE, CREATED_BY, UPDATED_BY)
            OUTPUT INSERTED.OFFER_ID
            VALUES (@type, @title, @mode, @json, @original, @stored, @mime, @size,
                @from, @to, @employee, @employee);";
        await using var connection = new SqlConnection(ConnectionString);
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 30 };
        Bind(command, offer, employeeKey);
        await connection.OpenAsync(cancellationToken);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task<bool> UpdateAsync(int id, OfferWrite offer, int employeeKey, CancellationToken cancellationToken)
    {
        const string sql = @"
            UPDATE dbo.TBL_CIP_OFFERS SET OFFER_TYPE=@type, TITLE=@title, CONTENT_MODE=@mode,
                CONTENT_JSON=@json, ORIGINAL_FILE_NAME=@original, STORED_FILE_NAME=@stored,
                CONTENT_TYPE=@mime, FILE_SIZE=@size, FROM_DATE=@from, TO_DATE=@to,
                UPDATED_BY=@employee, UPDATED_AT=SYSUTCDATETIME()
            WHERE OFFER_ID=@id;";
        await using var connection = new SqlConnection(ConnectionString);
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 30 };
        Bind(command, offer, employeeKey);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
        await connection.OpenAsync(cancellationToken);
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await using var command = new SqlCommand("DELETE dbo.TBL_CIP_OFFERS WHERE OFFER_ID=@id", connection) { CommandTimeout = 30 };
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
        await connection.OpenAsync(cancellationToken);
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static void AddToday(SqlCommand command, DateOnly? activeOn) =>
        command.Parameters.Add("@today", SqlDbType.Date).Value = activeOn.HasValue
            ? activeOn.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value;

    private static void Bind(SqlCommand command, OfferWrite offer, int employeeKey)
    {
        command.Parameters.Add("@type", SqlDbType.VarChar, 10).Value = offer.OfferType;
        command.Parameters.Add("@title", SqlDbType.NVarChar, 200).Value = offer.Title;
        command.Parameters.Add("@mode", SqlDbType.VarChar, 10).Value = offer.ContentMode;
        command.Parameters.Add("@json", SqlDbType.NVarChar, -1).Value = (object?)offer.ContentJson ?? DBNull.Value;
        command.Parameters.Add("@original", SqlDbType.NVarChar, 255).Value = (object?)offer.File?.OriginalName ?? DBNull.Value;
        command.Parameters.Add("@stored", SqlDbType.VarChar, 80).Value = (object?)offer.File?.StoredName ?? DBNull.Value;
        command.Parameters.Add("@mime", SqlDbType.VarChar, 100).Value = (object?)offer.File?.Mime ?? DBNull.Value;
        command.Parameters.Add("@size", SqlDbType.BigInt).Value = (object?)offer.File?.Size ?? DBNull.Value;
        command.Parameters.Add("@from", SqlDbType.Date).Value = offer.FromDate;
        command.Parameters.Add("@to", SqlDbType.Date).Value = offer.ToDate;
        command.Parameters.Add("@employee", SqlDbType.Int).Value = employeeKey;
    }

    private static OfferRecord Map(SqlDataReader reader, bool detail)
    {
        string? Text(string name)
        {
            var ordinal = reader.GetOrdinal(name);
            return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        }
        long? Long(string name)
        {
            var ordinal = reader.GetOrdinal(name);
            return reader.IsDBNull(ordinal) ? null : reader.GetInt64(ordinal);
        }
        var originalName = Text("ORIGINAL_FILE_NAME");
        var storedName = detail ? Text("STORED_FILE_NAME") : null;
        var contentType = detail ? Text("CONTENT_TYPE") : null;
        var fileSize = detail ? Long("FILE_SIZE") : null;
        var legacyFile = originalName is not null && storedName is not null && contentType is not null && fileSize is > 0
            ? new StoredOfferFile(originalName, storedName, contentType, fileSize.Value) : null;
        return new OfferRecord(
            reader.GetInt32(reader.GetOrdinal("OFFER_ID")),
            Text("OFFER_TYPE")!, Text("TITLE")!, Text("CONTENT_MODE")!,
            detail ? Text("CONTENT_JSON") : null,
            originalName, storedName, contentType, fileSize,
            reader.GetDateTime(reader.GetOrdinal("FROM_DATE")),
            reader.GetDateTime(reader.GetOrdinal("TO_DATE")),
            reader.GetDateTime(reader.GetOrdinal("CREATED_AT")),
            reader.GetDateTime(reader.GetOrdinal("UPDATED_AT")))
        {
            Files = detail ? OfferAttachmentMetadata.Read(Text("FILES_JSON"), legacyFile) : []
        };
    }
}
