using DialerApi.Api.Legacy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DialerApi.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/Dialer")]
public sealed class DialerOperationsController : EmployeeControllerBase
{
    [HttpPost("lead")]
    public ActionResult<string> AddLead(AddLeadRequest request)
    {
        if (RejectImpersonation(request.UserKey) is { } rejected) return rejected;
        var lead = new Dialer
        {
            CD_CLIENT_NAME = request.Name,
            CD_CONTACT = request.MobileNo,
            CD_PRODUCT = request.Product,
            CD_CALLER_ID = request.CallerID,
            CD_REMARKS = request.Remarks
        };
        var result = new Pickup().AddLead(lead, request.UserKey);
        return Ok(result > 0 ? "SuccessFul" : result == -1 ? "Lead already exists" : "Error");
    }

    [HttpPost("update")]
    public async Task<ActionResult<string>> Update(DialerUpdateRequest request)
    {
        if (RejectImpersonation(request.UserKey) is { } rejected) return rejected;
        var affected = await new Pickup().UpdateDialerAsync(
            request.Key, request.Status, request.Remarks ?? string.Empty, request.CallBackTime ?? string.Empty,
            request.CallBackDate ?? string.Empty, request.CallDuration, request.CallDate, request.UserKey,
            request.IsHLLAPBL, request.IsCibilBad, request.IsRealEstate);
        // ExecuteNonQuery returns -1 for successful procedures that use
        // SET NOCOUNT ON. The data layer reserves 0 for a caught failure.
        return affected != 0 ? Ok("Successful") : Problem("Dialer update failed.", statusCode: 500);
    }

    [HttpPost("lead-info-new")]
    public async Task<ActionResult<int>> InsertLeadInfo(ManualLeadRequest request)
    {
        if (RejectImpersonation(request.UserKey) is { } rejected) return rejected;
        var lead = new Dialer
        {
            CD_CLIENT_NAME = request.CD_CLIENT_NAME,
            CD_CONTACT = request.CD_CONTACT,
            CD_SALARY = request.CD_SALARY ?? string.Empty,
            CD_COMPANY = request.CD_COMPANY ?? string.Empty,
            CD_REMARKS = request.CD_REMARKS,
            CD_STATUS = request.CD_STATUS,
            CD_CALLBACK_DATE = request.CD_CALLBACK_DATE ?? string.Empty,
            CD_CALLBACK_TIME = request.CD_CALLBACK_TIME ?? string.Empty,
            CD_CALLER_DURATION = request.CD_CALLER_DURATION,
            CD_CALL_DATE_TIME = request.CD_CALL_DATE_TIME,
            CD_IS_HLLAPBL = request.IsHLLAPBL,
            CD_IS_CIBIL_BAD = request.IsCibilBad,
            CD_IS_REALESTATE = request.IsRealEstate
        };
        var key = await new Pickup().InsertLeadInfo_NewAsync(lead, request.UserKey);
        return key > 0 ? Ok(key) : Problem("Lead creation failed.", statusCode: 500);
    }

    [HttpPost("dialing-status")]
    public async Task<ActionResult<string>> UpdateDialingStatus([FromQuery] int key) =>
        await new Pickup().UpdateDialingStatusAsync(key) == "Success"
            ? Ok("Successful")
            : Problem("Dialing status update failed.", statusCode: 500);
}

public sealed record DialerUpdateRequest(
    int Key, string Status, string? Remarks, string? CallBackTime, string? CallBackDate,
    string CallDuration, string CallDate, int UserKey, int IsHLLAPBL, int IsCibilBad, int IsRealEstate);

public sealed record ManualLeadRequest(
    string CD_CLIENT_NAME, string CD_CONTACT, string? CD_SALARY, string? CD_COMPANY,
    string CD_REMARKS, string CD_STATUS, string? CD_CALLBACK_DATE, string? CD_CALLBACK_TIME,
    string CD_CALLER_DURATION, string CD_CALL_DATE_TIME, int UserKey,
    int IsHLLAPBL, int IsCibilBad, int IsRealEstate);

public sealed record AddLeadRequest(string Name, string MobileNo, string Product, string CallerID, string Remarks, int UserKey);
