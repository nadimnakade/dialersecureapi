using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;

namespace DialerApi.Api.Tests;

public sealed class RouteContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public RouteContractTests(WebApplicationFactory<Program> factory) =>
        _client = factory.WithWebHostBuilder(builder =>
                builder.UseSetting("Jwt:SigningKey", "route-contract-test-signing-key-32-bytes"))
            .CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    [Fact]
    public async Task LiveHealth_IsPublic()
    {
        var response = await _client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task MobileRoute_ExistsAndRequiresAuthentication(HttpMethod method, string path)
    {
        using var request = new HttpRequestMessage(method, path);
        if (method == HttpMethod.Post) request.Content = JsonContent.Create(new { });
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public static TheoryData<HttpMethod, string> ProtectedRoutes => new()
    {
        { HttpMethod.Get, "/api/v2/auth/status" },
        { HttpMethod.Get, "/api/Pickup/GetDialerData?UserKey=1" },
        { HttpMethod.Get, "/api/Pickup/GetCallerDataIndividual?UserKey=1&Key=1" },
        { HttpMethod.Get, "/api/Pickup/GetLeadnFollowupData?UserKey=1&Type=F" },
        { HttpMethod.Get, "/api/Pickup/GetCallerData?UserKey=1&Type=A&Pageindex=0" },
        { HttpMethod.Get, "/api/Pickup/GetLead?UserKey=1&PageIndex=0" },
        { HttpMethod.Get, "/api/Pickup/GetLeadCount?UserKey=1&Type=1" },
        { HttpMethod.Get, "/api/Pickup/GetProduct?UserKey=1" },
        { HttpMethod.Get, "/api/Pickup/products?UserKey=1" },
        { HttpMethod.Get, "/api/Pickup/callers?UserKey=1" },
        { HttpMethod.Get, "/api/Pickup/DashboardCounter?UserKey=1" },
        { HttpMethod.Get, "/api/Pickup/DialerLive?UserKey=1" },
        { HttpMethod.Get, "/api/Pickup/DialerLiveIndv?UserKey=1" },
        { HttpMethod.Get, "/api/Pickup/GetTeamCallLog?UserKey=1" },
        { HttpMethod.Get, "/api/Pickup/GetAttendance?UserKey=1" },
        { HttpMethod.Get, "/api/Pickup/GeneratePaySlip?UserKey=1" },
        { HttpMethod.Get, "/api/Pickup/SendEmail?Body=test" },
        { HttpMethod.Get, "/api/Pickup/GetPickupEntryData?UserKey=1" },
        { HttpMethod.Get, "/api/Pickup/GetPickupEntryDataNew?UserKey=1&Type=1" },
        { HttpMethod.Get, "/api/Pickup/GetCallerClients?UserKey=1&MobileNo=1" },
        { HttpMethod.Get, "/api/Pickup/GetClientDocuments?UserKey=1&MobileNo=1" },
        { HttpMethod.Get, "/api/Pickup/GetDailyLoginList?UserKey=1" },
        { HttpMethod.Get, "/api/Pickup/checkDND?MobileNo=1" },
        { HttpMethod.Post, "/api/Pickup/InsertDailyLogins" },
        { HttpMethod.Post, "/api/Pickup/daily-login" },
        { HttpMethod.Post, "/api/Pickup/UpdateDialingStatus?Key=1" },
        { HttpMethod.Post, "/api/Pickup/SaveRecording" },
        { HttpMethod.Post, "/api/Pickup/SaveDocuments" },
        { HttpMethod.Get, "/api/UpdateStatus/GetCaller?UserKey=1" },
        { HttpMethod.Get, "/api/UpdateStatus/ValidateLogin" },
        { HttpMethod.Get, "/api/UpdateStatus/GetRanking?UserKey=1" },
        { HttpMethod.Get, "/api/UpdateStatus/GetRankingOld?UserKey=1" },
        { HttpMethod.Get, "/api/UpdateStatus/GetPerformance?UserKey=1" },
        { HttpMethod.Get, "/api/UpdateStatus/GetDisbursalDetail?UserKey=1&LoanId=1" },
        { HttpMethod.Get, "/api/UpdateStatus/GetLoginDetails?UserKey=1&Type=1" },
        { HttpMethod.Post, "/api/UpdateStatus/FnSaveCallLogs" },
        { HttpMethod.Post, "/api/UpdateStatus/FnSaveCallLogsAll" },
        { HttpMethod.Post, "/api/UpdateStatus/FnSaveCallLogsIndv" },
        { HttpMethod.Post, "/api/UpdateStatus/fnSaveVersion?userKey=1&version=1" },
        { HttpMethod.Get, "/api/UpdateStatus/PostDataEntry?UserKey=1" },
        { HttpMethod.Post, "/api/Dialer/update" },
        { HttpMethod.Post, "/api/Dialer/lead" },
        { HttpMethod.Post, "/api/Dialer/lead-info-new" },
        { HttpMethod.Post, "/api/Dialer/dialing-status?key=1" },
        { HttpMethod.Get, "/api/offers" },
        { HttpMethod.Get, "/api/offers/1" },
        { HttpMethod.Get, "/api/offers/1/file" },
        { HttpMethod.Post, "/api/offers" },
        { HttpMethod.Put, "/api/offers/1" },
        { HttpMethod.Delete, "/api/offers/1" }
    };
}
