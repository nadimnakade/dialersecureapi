using System.ComponentModel.DataAnnotations;
using DialerApi.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace DialerApi.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/push")]
public sealed class PushController(IConfiguration configuration) : EmployeeControllerBase
{
    [HttpPost("devices")]
    public async Task<IActionResult> RegisterDevice(PushDeviceRequest request, CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString("DialerDatabase")
            ?? throw new InvalidOperationException("Dialer database is not configured.");
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await using var command = new SqlCommand(@"
            UPDATE TBL_DIALER_PUSH_DEVICE
               SET EMP_CODE = @EmployeeKey,
                   DEVICE_HASH = @DeviceHash,
                   PLATFORM = @Platform,
                   IS_ACTIVE = 1,
                   UPDATED_AT = GETDATE()
             WHERE TOKEN_HASH = @TokenHash;

            IF @@ROWCOUNT = 0
                INSERT INTO TBL_DIALER_PUSH_DEVICE
                    (EMP_CODE, DEVICE_HASH, FCM_TOKEN, TOKEN_HASH, PLATFORM, IS_ACTIVE, CREATED_AT, UPDATED_AT)
                VALUES
                    (@EmployeeKey, @DeviceHash, @Token, @TokenHash, @Platform, 1, GETDATE(), GETDATE());", connection, transaction);
        command.Parameters.AddWithValue("@EmployeeKey", EmployeeKey);
        command.Parameters.AddWithValue("@DeviceHash", DeviceIdentity.Hash(request.DeviceId));
        command.Parameters.AddWithValue("@Token", request.Token.Trim());
        command.Parameters.AddWithValue("@TokenHash", DeviceIdentity.Hash(request.Token));
        command.Parameters.AddWithValue("@Platform", request.Platform.Trim().ToLowerInvariant());
        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }
}

public sealed record PushDeviceRequest(
    [property: Required, MaxLength(2048)] string Token,
    [property: Required, MaxLength(20)] string Platform,
    [property: Required, MaxLength(200)] string DeviceId);
