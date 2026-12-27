namespace DialerApi.Api.Data;

public interface IEmployeeRepository
{
    Task<EmployeeIdentity?> ValidateLoginAsync(string userName, string password, string deviceId, string loginType, CancellationToken cancellationToken);
    Task<bool> IsActiveAsync(int userKey, CancellationToken cancellationToken);
}

public sealed record EmployeeIdentity(
    int UserKey,
    int EmployeeNumber,
    string EmployeeName,
    string UserName,
    long DesignationId,
    string Designation,
    long RoleId,
    string Role,
    string Location,
    string Email);
