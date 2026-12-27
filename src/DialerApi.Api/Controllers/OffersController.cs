using System.Text.Json;
using DialerApi.Api.Auth;
using DialerApi.Api.Offers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace DialerApi.Api.Controllers;

public sealed class OfferForm
{
    public string? OfferType { get; set; }
    public string? Title { get; set; }
    public string? ContentMode { get; set; }
    public string? ContentJson { get; set; }
    public string? FromDate { get; set; }
    public string? ToDate { get; set; }
    public IFormFile? File { get; set; }
}

[ApiController]
[Authorize]
[Route("api/offers")]
public sealed class OffersController(
    IOffersRepository offers, IOfferFileStorage files, IOptions<JwtOptions> jwtOptions, TimeProvider clock)
    : EmployeeControllerBase
{
    private DateOnly? VisibilityDate => User.IsInRole("1") || User.IsInRole("2")
        ? null
        : DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(),
            TimeZoneInfo.FindSystemTimeZoneById(jwtOptions.Value.TimeZoneId)).DateTime);

    [HttpGet("login-announcements")]
    public async Task<IActionResult> LoginAnnouncements(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(),
            TimeZoneInfo.FindSystemTimeZoneById(jwtOptions.Value.TimeZoneId)).DateTime);
        var current = await offers.ListLoginAnnouncementsAsync(today, cancellationToken);
        Response.Headers.CacheControl = "private, no-store";
        return Ok(current.Select(MapDetail));
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? offerType = null, [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        page = Math.Clamp(page, 1, 100000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        offerType = offerType?.Trim().ToUpperInvariant();
        if (offerType is not null and not ("BANK" or "CONTEST"))
            return BadRequest(new { error = "Invalid offer type." });
        search = search?.Trim();
        if (search?.Length > 100) return BadRequest(new { error = "Search is too long." });
        var escapedSearch = string.IsNullOrEmpty(search) ? null
            : "%" + search.Replace("\\", "\\\\").Replace("%", "\\%")
                .Replace("_", "\\_").Replace("[", "\\[") + "%";

        var result = await offers.ListAsync(page, pageSize, offerType, escapedSearch, VisibilityDate, cancellationToken);
        return Ok(new { total = result.Total, page, pageSize, rows = result.Rows.Select(MapSummary) });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        var offer = await offers.FindAsync(id, VisibilityDate, cancellationToken);
        return offer is null ? NotFound() : Ok(MapDetail(offer));
    }

    [HttpPost]
    [Authorize(Policy = "OffersAdmin")]
    [RequestSizeLimit(OfferFileStorage.MaximumFileBytes + 1024 * 1024)]
    public async Task<IActionResult> Create([FromForm] OfferForm form, CancellationToken cancellationToken)
    {
        var error = OfferFormValidation.Validate(form, null);
        if (error is not null) return BadRequest(new { error });
        StoredOfferFile? saved;
        try { saved = await files.SaveAsync(form.File, cancellationToken); }
        catch (BadHttpRequestException ex) { return BadRequest(new { error = ex.Message }); }
        try
        {
            var id = await offers.CreateAsync(ToWrite(form, saved), EmployeeKey, cancellationToken);
            return CreatedAtAction(nameof(Get), new { id }, new { id });
        }
        catch
        {
            files.Delete(saved?.StoredName);
            throw;
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "OffersAdmin")]
    [RequestSizeLimit(OfferFileStorage.MaximumFileBytes + 1024 * 1024)]
    public async Task<IActionResult> Update(int id, [FromForm] OfferForm form, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        var existing = await offers.FindAsync(id, null, cancellationToken);
        if (existing is null) return NotFound();
        var error = OfferFormValidation.Validate(form, existing);
        if (error is not null) return BadRequest(new { error });
        StoredOfferFile? saved;
        try { saved = await files.SaveAsync(form.File, cancellationToken); }
        catch (BadHttpRequestException ex) { return BadRequest(new { error = ex.Message }); }
        var activeFile = form.ContentMode == "FILE"
            ? saved ?? FromExisting(existing)
            : null;
        try
        {
            if (!await offers.UpdateAsync(id, ToWrite(form, activeFile), EmployeeKey, cancellationToken))
            {
                files.Delete(saved?.StoredName);
                return NotFound();
            }
            if (existing.StoredFileName != activeFile?.StoredName) files.Delete(existing.StoredFileName);
            return NoContent();
        }
        catch
        {
            files.Delete(saved?.StoredName);
            throw;
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "OffersAdmin")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        var existing = await offers.FindAsync(id, null, cancellationToken);
        if (existing is null || !await offers.DeleteAsync(id, cancellationToken)) return NotFound();
        files.Delete(existing.StoredFileName);
        return NoContent();
    }

    [HttpGet("{id:int}/file")]
    public async Task<IActionResult> Download(int id, CancellationToken cancellationToken)
        => await DownloadFile(id, null, cancellationToken);

    [HttpGet("{id:int}/files/{fileId}")]
    public async Task<IActionResult> DownloadAttachment(int id, string fileId, CancellationToken cancellationToken)
        => await DownloadFile(id, fileId, cancellationToken);

    private async Task<IActionResult> DownloadFile(int id, string? fileId, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        var offer = await offers.FindAsync(id, VisibilityDate, cancellationToken);
        if (offer?.ContentMode != "FILE") return NotFound();
        var file = fileId is null ? offer.Files.FirstOrDefault()
            : offer.Files.FirstOrDefault(candidate => candidate.StoredName == fileId);
        if (file is null) return NotFound();
        var path = files.Resolve(file.StoredName);
        if (path is null || !System.IO.File.Exists(path)) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "private, no-store";
        return file.Mime.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
            ? PhysicalFile(path, file.Mime)
            : PhysicalFile(path, file.Mime, file.OriginalName);
    }

    private static StoredOfferFile? FromExisting(OfferRecord offer) => offer.StoredFileName is null
        ? null
        : new StoredOfferFile(offer.OriginalFileName ?? "offer", offer.StoredFileName,
            offer.ContentType ?? "application/octet-stream", offer.FileSize ?? 0);

    private static OfferWrite ToWrite(OfferForm form, StoredOfferFile? file) => new(
        form.OfferType!, form.Title!, form.ContentMode!, form.ContentMode == "EDITOR" ? form.ContentJson : null,
        file, DateOnly.ParseExact(form.FromDate!, "yyyy-MM-dd").ToDateTime(TimeOnly.MinValue),
        DateOnly.ParseExact(form.ToDate!, "yyyy-MM-dd").ToDateTime(TimeOnly.MinValue));

    private static object MapSummary(OfferRecord offer) => new
    {
        id = offer.Id, offerType = offer.OfferType, title = offer.Title, contentMode = offer.ContentMode,
        fileName = offer.OriginalFileName,
        fromDate = offer.FromDate.ToString("yyyy-MM-dd"), toDate = offer.ToDate.ToString("yyyy-MM-dd"),
        createdAt = offer.CreatedAt, updatedAt = offer.UpdatedAt
    };

    private static object MapDetail(OfferRecord offer) => new
    {
        id = offer.Id, offerType = offer.OfferType, title = offer.Title, contentMode = offer.ContentMode,
        contentJson = offer.ContentJson, fileName = offer.OriginalFileName,
        files = offer.Files.Select(file => new { id = file.StoredName, name = file.OriginalName,
            size = file.Size, contentType = file.Mime }),
        fromDate = offer.FromDate.ToString("yyyy-MM-dd"), toDate = offer.ToDate.ToString("yyyy-MM-dd")
    };
}

public static class OfferFormValidation
{
    public static string? Validate(OfferForm form, OfferRecord? existing)
    {
        form.OfferType = form.OfferType?.Trim().ToUpperInvariant();
        form.ContentMode = form.ContentMode?.Trim().ToUpperInvariant();
        form.Title = form.Title?.Trim();
        if (form.OfferType is not ("BANK" or "CONTEST")) return "Choose Bank Offer or Contest Offer.";
        if (form.ContentMode is not ("FILE" or "EDITOR")) return "Choose upload or editor.";
        if (string.IsNullOrWhiteSpace(form.Title) || form.Title.Length > 200) return "Enter a title of up to 200 characters.";
        if (!DateOnly.TryParseExact(form.FromDate, "yyyy-MM-dd", out var from)
            || !DateOnly.TryParseExact(form.ToDate, "yyyy-MM-dd", out var to) || from >= to)
            return "To date must be after from date; the offer stops showing on the to date.";
        if (form.ContentMode == "EDITOR")
        {
            if (form.File is not null) return "Editor offers cannot also contain an attachment.";
            if (!ValidDocument(form.ContentJson)) return "Add formatted offer content (maximum 50,000 characters).";
        }
        else
        {
            form.ContentJson = null;
            if (form.File is null && existing?.ContentMode != "FILE") return "Choose a PDF, Word or Excel file.";
            if (form.File is not null && form.File.Length is <= 0 or > OfferFileStorage.MaximumFileBytes)
                return "File must be between 1 byte and 20 MB.";
        }
        return null;
    }

    private static bool ValidDocument(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > 200_000) return false;
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array || document.RootElement.GetArrayLength() is < 1 or > 300) return false;
            var characters = 0;
            foreach (var block in document.RootElement.EnumerateArray())
            {
                if (block.ValueKind != JsonValueKind.Object || !block.TryGetProperty("type", out var type)
                    || type.GetString() is not ("p" or "h2" or "h3" or "ul" or "ol")) return false;
                if (!block.TryGetProperty("align", out var align) || align.GetString() is not ("left" or "center" or "right")) return false;
                if (!block.TryGetProperty("runs", out var runs) || runs.ValueKind != JsonValueKind.Array || runs.GetArrayLength() > 500) return false;
                foreach (var run in runs.EnumerateArray())
                {
                    if (run.ValueKind != JsonValueKind.Object || !run.TryGetProperty("text", out var text)
                        || text.ValueKind != JsonValueKind.String) return false;
                    characters += text.GetString()!.Length;
                    if (characters > 50_000) return false;
                    foreach (var mark in new[] { "bold", "italic", "underline" })
                        if (run.TryGetProperty(mark, out var value) && value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return false;
                }
            }
            return characters > 0;
        }
        catch (JsonException) { return false; }
        catch (InvalidOperationException) { return false; }
    }
}
