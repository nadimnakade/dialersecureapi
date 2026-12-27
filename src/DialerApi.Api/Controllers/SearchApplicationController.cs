using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace DialerApi.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/Pickup/SearchApplication")]
public sealed class SearchApplicationController(IConfiguration configuration) : EmployeeControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] int UserKey,
        [FromQuery] int iDisplayStart = 0,
        [FromQuery] int iDisplayLength = 10,
        [FromQuery] int iSortCol_0 = 0,
        [FromQuery] string? sSortDir_0 = null,
        [FromQuery] string? sSearch = null,
        [FromQuery] string? FLoginRegion = null,
        [FromQuery] string? FBank = null,
        [FromQuery] string? FSupervisor = null,
        [FromQuery] string? FCaller = null,
        [FromQuery] string? FStatus = null,
        [FromQuery] string? FAppDate = null,
        [FromQuery] string? sEcho = null,
        [FromQuery] int? draw = null,
        CancellationToken cancellationToken = default)
    {
        if (RejectImpersonation(UserKey) is { } rejected) return rejected;
        if (iDisplayStart < 0 || iDisplayLength < -1 || iSortCol_0 is < 0 or > 14 ||
            sSearch?.Length > 50 || sEcho?.Length > 20 ||
            new[] { FLoginRegion, FBank, FSupervisor, FCaller, FStatus, FAppDate }
                .Any(value => value?.Length > 20))
            return BadRequest("Invalid table paging parameters.");

        var pageSize = iDisplayLength == -1 ? 100 : Math.Clamp(iDisplayLength, 1, 100);
        var sortDirection = string.Equals(sSortDir_0, "desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";
        var connectionString = configuration.GetConnectionString("DialerDatabase")
            ?? throw new InvalidOperationException("Dialer database is not configured.");

        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand("USP_CIP_GET_CLIENT_DETAILS_CUSTOM_PAGING", connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 30
        };
        command.Parameters.Add("@DisplayStart", SqlDbType.Int).Value = iDisplayStart + 1;
        command.Parameters.Add("@DisplayLength", SqlDbType.Int).Value = pageSize;
        command.Parameters.Add("@SortCol", SqlDbType.Int).Value = iSortCol_0 switch
        {
            2 => 1, 7 => 6, 10 => 9, 13 => 12, _ => iSortCol_0
        };
        command.Parameters.Add("@SortDir", SqlDbType.VarChar, 4).Value = sortDirection;
        command.Parameters.Add("@SearchText", SqlDbType.VarChar, 50).Value = sSearch ?? string.Empty;
        command.Parameters.Add("@UserKey", SqlDbType.Int).Value = UserKey;
        foreach (var (name, value) in new[] {
            ("FLoginRegion", FLoginRegion), ("FBank", FBank),
            ("FSupervisor", FSupervisor), ("FCaller", FCaller),
            ("FStatus", FStatus), ("FAppDate", FAppDate) })
            command.Parameters.Add("@" + name, SqlDbType.VarChar, 20).Value =
                string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim();

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var columns = Enumerable.Range(0, reader.FieldCount)
            .ToDictionary(reader.GetName, value => value, StringComparer.OrdinalIgnoreCase);
        var rows = new List<Dictionary<string, string>>();
        var filteredCount = 0;
        while (await reader.ReadAsync(cancellationToken))
        {
            if (filteredCount == 0 && columns.TryGetValue("TotalCount", out var countColumn) && !reader.IsDBNull(countColumn))
                filteredCount = Convert.ToInt32(reader.GetValue(countColumn));

            string Value(string name) => columns.TryGetValue(name, out var index) && !reader.IsDBNull(index)
                ? Convert.ToString(reader.GetValue(index)) ?? string.Empty
                : string.Empty;

            rows.Add(new Dictionary<string, string>
            {
                ["UniqId"] = Value("id"),
                ["app_no"] = Value("app_no"),
                ["app_date"] = Value("app_date"),
                ["los_no"] = Value("los_no"),
                ["loan_name"] = Value("loan_name"),
                ["loan_amnt"] = Value("loan_amnt"),
                ["client_name"] = Value("client_name"),
                ["bank_name"] = Value("bank_name"),
                ["disbursed_amnt"] = Value("amnt_disbursed"),
                ["disbursal_date"] = Value("disbursal_date"),
                ["tel_caller_name"] = Value("tel_caller_name"),
                ["cpv_status"] = Value("cpv_status"),
                ["remarks"] = Value("remarks"),
                ["StatusDesc"] = Value("statusdesc"),
                ["UpdatedOn"] = Value("updatedon")
            });
        }

        return Ok(new
        {
            sEcho = sEcho ?? "0",
            iTotalRecords = filteredCount,
            iTotalDisplayRecords = filteredCount,
            aaData = rows,
            draw = draw ?? 0,
            recordsTotal = filteredCount,
            recordsFiltered = filteredCount,
            data = rows
        });
    }
}
