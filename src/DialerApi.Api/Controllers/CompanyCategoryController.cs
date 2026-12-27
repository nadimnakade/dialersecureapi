using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace DialerApi.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/Pickup/CompanyCategory")]
public sealed class CompanyCategoryController(IConfiguration configuration) : EmployeeControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] int UserKey,
        [FromQuery] int iDisplayStart = 0,
        [FromQuery] int iDisplayLength = 10,
        [FromQuery] int iSortCol_0 = 0,
        [FromQuery] string? sSortDir_0 = null,
        [FromQuery] string? sSearch = null,
        [FromQuery] int ProductKey = 0,
        [FromQuery] int BankKey = 0,
        [FromQuery] int? draw = null,
        CancellationToken cancellationToken = default)
    {
        if (RejectImpersonation(UserKey) is { } rejected) return rejected;
        if (iDisplayStart < 0 || iDisplayLength < -1 || iSortCol_0 is < 0 or > 3 ||
            ProductKey < 0 || BankKey < 0 || sSearch?.Length > 50)
            return BadRequest("Invalid company category query parameters.");

        var pageSize = iDisplayLength == -1 ? 100 : Math.Clamp(iDisplayLength, 1, 100);
        var connectionString = configuration.GetConnectionString("DialerDatabase")
            ?? throw new InvalidOperationException("Dialer database is not configured.");

        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand("USP_GET_COMPANY_CATEGORY", connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 30
        };
        command.Parameters.Add("@DisplayStart", SqlDbType.Int).Value = iDisplayStart;
        command.Parameters.Add("@DisplayLength", SqlDbType.Int).Value = pageSize;
        command.Parameters.Add("@SortCol", SqlDbType.Int).Value = iSortCol_0 switch { 2 => 3, 3 => 2, _ => iSortCol_0 };
        command.Parameters.Add("@SortDir", SqlDbType.VarChar, 10).Value =
            string.Equals(sSortDir_0, "desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";
        command.Parameters.Add("@SearchText", SqlDbType.VarChar, 50).Value = sSearch ?? string.Empty;
        command.Parameters.Add("@ProductKey", SqlDbType.Int).Value = ProductKey;
        command.Parameters.Add("@BankKey", SqlDbType.Int).Value = BankKey;

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<object>();
        var count = 0;
        while (await reader.ReadAsync(cancellationToken))
        {
            var total = reader.GetOrdinal("TotalCount");
            if (!reader.IsDBNull(total)) count = Convert.ToInt32(reader.GetValue(total));
            string Value(string name)
            {
                var index = reader.GetOrdinal(name);
                return reader.IsDBNull(index) ? string.Empty : Convert.ToString(reader.GetValue(index)) ?? string.Empty;
            }
            rows.Add(new { NAME = Value("NAME"), CATEGORY = Value("CATEGORY"),
                BANK = Value("BANK"), PRODUCT = Value("PRODUCT") });
        }

        return Ok(new { draw = draw ?? 0, recordsTotal = count, recordsFiltered = count,
            data = rows, iTotalRecords = count, iTotalDisplayRecords = count, aaData = rows });
    }
}
