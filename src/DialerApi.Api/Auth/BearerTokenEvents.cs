using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using DialerApi.Api.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace DialerApi.Api.Auth;

public static class BearerTokenEvents
{
    public static JwtBearerEvents Create() => new()
    {
        OnTokenValidated = async context =>
        {
            var userKeyText = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
            var expectedDeviceHash = context.Principal?.FindFirstValue("device_hash");
            var deviceId = context.Request.Headers["X-Device-Id"].FirstOrDefault();
            if (!int.TryParse(userKeyText, out var userKey)
                || string.IsNullOrWhiteSpace(deviceId)
                || string.IsNullOrWhiteSpace(expectedDeviceHash)
                || !DeviceIdentity.Matches(deviceId, expectedDeviceHash))
            {
                context.Fail("The access token is not valid for this device.");
                return;
            }
            var repository = context.HttpContext.RequestServices.GetRequiredService<IEmployeeRepository>();
            if (!await repository.IsActiveAsync(userKey, context.HttpContext.RequestAborted))
                context.Fail("The employee account is inactive.");
        },
        OnChallenge = async context =>
        {
            context.HandleResponse();
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";
            await JsonSerializer.SerializeAsync(context.Response.Body, new
            {
                type = "https://httpstatuses.com/401",
                title = "Authentication required",
                status = 401,
                detail = "The session is missing, expired, inactive, or belongs to another device."
            });
        }
    };
}
