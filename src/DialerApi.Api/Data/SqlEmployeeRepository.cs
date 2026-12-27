using System.Data;
using Microsoft.Data.SqlClient;

namespace DialerApi.Api.Data;

public sealed class SqlEmployeeRepository(IConfiguration configuration) : IEmployeeRepository
{
    private string ConnectionString => configuration.GetConnectionString("DialerDatabase")
        ?? throw new InvalidOperationException("ConnectionStrings:DialerDatabase is not configured.");

    public async Task<EmployeeIdentity?> ValidateLoginAsync(
        string userName, string password, string deviceId, string loginType, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await using var command = new SqlCommand("USP_CIP_GET_EMPLOYEE_LOGIN_DETAIL_API", connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 30
        };
        command.Parameters.Add("@UserName", SqlDbType.VarChar, 100).Value = userName;
        command.Parameters.Add("@Password", SqlDbType.VarChar, 200).Value = password;
        command.Parameters.Add("@UUID", SqlDbType.VarChar, 200).Value = deviceId;
        command.Parameters.Add("@Type", SqlDbType.VarChar, 30).Value = loginType;
        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new EmployeeIdentity(
            reader.GetInt32Value("Key"),
            reader.GetInt32Value("EmployeeNo"),
            reader.GetStringValue("EmployeeName"),
            reader.GetStringValue("UserName"),
            reader.GetInt64Value("DesignationID"),
            reader.GetStringValue("DesignationDesc"),
            reader.GetInt64Value("RoleID"),
            reader.GetStringValue("RoleDesc"),
            reader.GetStringValue("LocationDesc"),
            reader.GetStringValue("EmailId"));
    }

    public async Task<bool> IsActiveAsync(int userKey, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await using var command = new SqlCommand("USP_CIP_GET_EMPLOYEE_ACTIVE_STATUS_API", connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 15
        };
        command.Parameters.Add("@UserKey", SqlDbType.Int).Value = userKey;
        await connection.OpenAsync(cancellationToken);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null and not DBNull && Convert.ToBoolean(result);
    }
}

internal static class SqlDataReaderExtensions
{
    public static string GetStringValue(this SqlDataReader reader, string name)
    {
        var ordinal = reader.GetOrdinal(name);
        return reader.IsDBNull(ordinal) ? string.Empty : Convert.ToString(reader.GetValue(ordinal)) ?? string.Empty;
    }

    public static int GetInt32Value(this SqlDataReader reader, string name)
    {
        var ordinal = reader.GetOrdinal(name);
        return reader.IsDBNull(ordinal) ? 0 : Convert.ToInt32(reader.GetValue(ordinal));
    }

    public static long GetInt64Value(this SqlDataReader reader, string name)
    {
        var ordinal = reader.GetOrdinal(name);
        return reader.IsDBNull(ordinal) ? 0 : Convert.ToInt64(reader.GetValue(ordinal));
    }
}
