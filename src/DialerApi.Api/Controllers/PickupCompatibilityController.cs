using DialerApi.Api.Legacy;
using DialerApi.Api.Storage;
using DialerApi.Api.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DialerApi.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/Pickup/[action]")]
public sealed class PickupCompatibilityController(
    IRecordingStorage recordingStorage,
    IWhistleblowerService whistleblower) : EmployeeControllerBase
{
    [AcceptVerbs("GET", "POST")]
    public ActionResult GetDialerData(int UserKey) => ForUser(UserKey, () => new Dialer().FetchDialerData(UserKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetDialerNotUpdatedData(int UserKey) => ForUser(UserKey, () => new Dialer().FetchDialerNotUpdateData(UserKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetCallerDataIndividual(int UserKey, int Key) => ForUser(UserKey, () => new Dialer().FetchCallingDataIndividual(UserKey, Key));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetLeadnFollowupData(int UserKey, string Type) => ForUser(UserKey, () => new Dialer().FetchLeadnFollowupData(UserKey, Type));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetCallerData(int UserKey, string Type, int Pageindex = 0) => ForUser(UserKey, () => new Dialer().FetchCallerData(UserKey, Type, Pageindex));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetLead(int UserKey, int PageIndex = 0) => ForUser(UserKey, () => new Dialer().GetLead(UserKey, PageIndex));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetLeadCount(int UserKey, int Type) => ForUser(UserKey, () => new Dialer().GetLeadCount(UserKey, Type));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetProduct(int UserKey) => ForUser(UserKey, () => new Pickup().GetProduct(UserKey));

    [HttpGet("/api/Pickup/products")]
    public ActionResult Products(int userKey) => GetProduct(userKey);

    [HttpGet("/api/Pickup/callers")]
    public ActionResult Callers(int userKey) => ForUser(userKey, () => new Pickup().GetCaller(userKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult DashboardCounter(int UserKey) => ForUser(UserKey, () => new Dialer().DashboardCounter(UserKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult DialerLive(int UserKey) => ForUser(UserKey, () => new Dialer().DialerLive(UserKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult DialerLiveIndv(int UserKey) => ForUser(UserKey, () => new Dialer().DialerLiveIndv(UserKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetTeamCallLog(int UserKey) => ForUser(UserKey, () => new Dialer().CallLogLive(UserKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetAttendance(int UserKey) => ForUser(UserKey, () => new Dialer().GetAttendance(UserKey));

    [HttpGet]
    public ActionResult GeneratePaySlip(int UserKey, string? Year = null, string? Month = null) =>
        ForUser(UserKey, () => "https://images.sampletemplates.com/wp-content/uploads/2016/07/21162516/Full-Payslip-Template.jpeg");

    [HttpGet]
    public async Task<ActionResult<string>> SendEmail(string Body, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(Body) || Body.Length > 10_000)
            return BadRequest(Problem("Message is required and must be below 10,000 characters.", statusCode: 400));
        await whistleblower.SendAsync(User.Identity?.Name ?? EmployeeKey.ToString(), Body, cancellationToken);
        return Ok("Email Sent");
    }

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetPickupEntryData(int UserKey) => ForUser(UserKey, () => new Pickup().FetchPickupData(UserKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetPickupEntryDataNew(int UserKey, int Type) => ForUser(UserKey, () => new Pickup().FetchPickupDataNew(UserKey, Type));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetCallerClients(int UserKey, string MobileNo) => ForUser(UserKey, () => new Dialer().GetCallerClients(UserKey, MobileNo));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetClientDocuments(int UserKey, string MobileNo) => ForUser(UserKey, () => new Dialer().GetClientDocuments(UserKey, MobileNo));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetDailyLoginList(int UserKey, string SearchText = "") => ForUser(UserKey, () => new Pickup().GetDailyLoginList(UserKey, SearchText));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetApplications(int UserKey, string SearchText = "") => ForUser(UserKey, () => new Pickup().GetApplications(UserKey, SearchText));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetDisbursedList(int UserKey, string SearchText = "") => ForUser(UserKey, () => new Pickup().GetDisbursedList(UserKey, SearchText));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetIncentive(int UserKey) => ForUser(UserKey, () => new Pickup().GetIncentive(UserKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetSpinConfig(int UserKey) => ForUser(UserKey, () => new Pickup().GetSpinConfig(UserKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetSpinCount(int UserKey) => ForUser(UserKey, () => new Pickup().GetSpinCount(UserKey));

    [HttpPost]
    public async Task<ActionResult<string>> UpdateDialingStatus(int Key) =>
        await new Pickup().UpdateDialingStatusAsync(Key) == "Success" ? Ok("Successful") : Problem(statusCode: 500);

    [HttpPost]
    public ActionResult InsertDailyLogins(
        int Product, string Banks, string LOSNo, string AppNo, int Region, string ClientName,
        string Contact, decimal? LoginAmt, string Remarks, int UserKey)
    {
        if (RejectImpersonation(UserKey) is { } rejected) return rejected;
        var result = new Pickup().InsertDailyLogins(Product, Banks, LOSNo, AppNo, Region, ClientName, Contact, LoginAmt, Remarks, UserKey);
        return Ok(result > 0 ? "Successful" : "Not Ok");
    }

    [HttpPost("/api/Pickup/daily-login")]
    public ActionResult DailyLogin([FromBody] DailyLoginRequest request) => InsertDailyLogins(
        request.Product, request.Banks, request.LOSNo ?? string.Empty, request.AppNo ?? string.Empty, request.Region,
        request.ClientName, request.Contact, request.LoginAmt, request.Remarks ?? string.Empty, request.UserKey);

    [HttpPost]
    public ActionResult InsertSpinWheelHistory(int userkey, int prizeid)
    {
        if (RejectImpersonation(userkey) is { } rejected) return rejected;
        return Ok(new Pickup().InsertSpinWheelHistory(userkey, prizeid));
    }

    [HttpGet]
    public ActionResult checkDND(string MobileNo) => Ok(new Pickup().checkDND(MobileNo));

    [HttpPost]
    [RequestSizeLimit(52_428_800)]
    public async Task<ActionResult<string>> SaveRecording(
        [FromForm] RecordingUploadRequest request,
        CancellationToken cancellationToken)
    {
        RecordingSaveResult saved;
        try
        {
            saved = await recordingStorage.SaveAsync(EmployeeKey, request.Recording, cancellationToken);
        }
        catch (InvalidDataException exception)
        {
            return BadRequest(Problem(exception.Message, statusCode: 400));
        }

        if (saved.IsDuplicate) return Ok("Success");
        try
        {
            var dateFolder = DateTime.Now.ToString("ddMMyyyy");
            var result = new Pickup().fnSaveRecordingDetail(request.CD_KEY, EmployeeKey.ToString(), request.FileName, dateFolder, request.CD_CONTACT);
            if (result <= 0) throw new InvalidOperationException("Recording metadata was not saved.");
            return Ok("Success");
        }
        catch
        {
            await recordingStorage.DeleteAsync(saved.Path, cancellationToken);
            throw;
        }
    }

    [HttpPost]
    [RequestSizeLimit(10_485_760)]
    public async Task<ActionResult<string>> SaveDocuments(
        [FromForm] DocumentUploadRequest request,
        CancellationToken cancellationToken)
    {
        if (request.File.Length is <= 0 or > 10_485_760)
            return BadRequest(Problem("Document size is invalid.", statusCode: 400));
        await using var input = request.File.OpenReadStream();
        using var memory = new MemoryStream((int)request.File.Length);
        await input.CopyToAsync(memory, cancellationToken);
        var result = new Dialer().fnSaveDocuments(memory.ToArray(), EmployeeKey.ToString(), Path.GetFileName(request.FileName), request.MobileNo, request.FileType, request.Name);
        return result > 0 ? Ok("Success") : Problem("Document metadata was not saved.", statusCode: 500);
    }

    private ActionResult ForUser<T>(int userKey, Func<T> operation)
    {
        if (RejectImpersonation(userKey) is { } rejected) return rejected;
        return Ok(operation());
    }
}

public sealed class RecordingUploadRequest
{
    public required IFormFile Recording { get; init; }
    public required string FileName { get; init; }
    public int CD_KEY { get; init; }
    public required string CD_CONTACT { get; init; }
}

public sealed class DocumentUploadRequest
{
    public required IFormFile File { get; init; }
    public required string FileName { get; init; }
    public required string MobileNo { get; init; }
    public required string FileType { get; init; }
    public required string Name { get; init; }
}

public sealed record DailyLoginRequest(
    int Product, string Banks, string? LOSNo, string? AppNo, int Region, string ClientName,
    string Contact, decimal? LoginAmt, string? Remarks, int UserKey);
