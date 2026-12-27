using DialerApi.Api.Legacy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DialerApi.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/UpdateStatus/[action]")]
public sealed class UpdateStatusCompatibilityController : EmployeeControllerBase
{
    [HttpGet]
    public ActionResult ValidateLogin() => Ok(new[] { new Dialer().LoginCheck(User.FindFirst("username")?.Value ?? string.Empty) });

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetCaller(int UserKey) => ForUser(UserKey, () => new Pickup().GetCaller(UserKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetRanking(int UserKey) => ForUser(UserKey, () => new Dialer().GetRanking(UserKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetRankingOld(int UserKey) => ForUser(UserKey, () => new Dialer().GetRankingOld(UserKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetPerformance(int UserKey) => ForUser(UserKey, () => new Dialer().GetPerformance(UserKey));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetDisbursalDetail(int UserKey, string LoanId) => ForUser(UserKey, () => new Dialer().GetDisbursalDtl(UserKey, LoanId));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetDisbursalDtl(int UserKey, string LoanId) => GetDisbursalDetail(UserKey, LoanId);

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetLoginDetails(int UserKey, int Type) => ForUser(UserKey, () => new Dialer().GetLoginDtls(UserKey, Type));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetLoginDtls(int UserKey, int Type) => GetLoginDetails(UserKey, Type);

    [AcceptVerbs("GET", "POST")]
    public ActionResult IsAttendanceMarked(int UserKey, int Type) => ForUser(UserKey, () => new Dialer().IsAttendanceMarked(UserKey, Type));

    [AcceptVerbs("GET", "POST")]
    public ActionResult GetClientsBirthday(int UserKey) => ForUser(UserKey, () => new Dialer().GetClientsBirthday(UserKey));

    [HttpPost]
    public ActionResult FnSaveCallLogs([FromBody] List<CallLogList> logs) => SaveLogs(logs, value => new Dialer().FnSaveCallLogs(value));

    [HttpPost]
    public ActionResult FnSaveCallLogsAll([FromBody] List<CallLogList> logs) => SaveLogs(logs, value => new Dialer().FnSaveCallLogsAll(value));

    [HttpPost]
    public ActionResult FnIndvCallLog([FromBody] List<CallLogList> logs) => SaveLogs(logs, value => new Dialer().FnIndvCallLog(value));

    [HttpPost]
    public ActionResult FnSaveCallLogsIndv([FromBody] CallLogList log)
    {
        if (RejectImpersonation(log.userkey) is { } rejected) return rejected;
        return Ok(new Dialer().FnSaveCallLogsIndv(log) > 0 ? "Ok" : "Not Ok");
    }

    [HttpPost]
    public ActionResult fnSaveVersion(int userKey, string version)
    {
        if (RejectImpersonation(userKey) is { } rejected) return rejected;
        return Ok(new Dialer().fnSaveVersion(userKey, version));
    }

    [HttpGet]
    public ActionResult PostDataEntry(
        int PickupKey, string Name, string MobileNo, string Banks, string PickupType,
        string Product, string CallerUserID, string PickupFrom, string PickupTo,
        string PickupDate, string PickupRegion, string Address, string Remarks, int UserKey)
    {
        if (RejectImpersonation(UserKey) is { } rejected) return rejected;
        var pickup = new Pickup
        {
            PickupKey = PickupKey,
            Name = Name,
            MobileNo = MobileNo,
            Banks = Banks,
            PickupType = PickupType,
            Product = Product,
            CallerUserID = CallerUserID,
            PickupTimeFrom = PickupFrom,
            PickupTimeTo = PickupTo,
            PickupDate = PickupDate,
            LoginRegion = PickupRegion,
            Address = Address,
            Remarks = Remarks
        };
        return Ok(new Pickup().Manage(pickup, UserKey) > 0 ? "SuccessFul" : "Not Ok");
    }

    private ActionResult SaveLogs(List<CallLogList> logs, Func<List<CallLogList>, int> save)
    {
        if (logs.Count == 0) return Ok("Ok");
        if (logs.Any(log => log.userkey != EmployeeKey)) return Forbid();
        return Ok(save(logs) > 0 ? "Ok" : "Not Ok");
    }

    private ActionResult ForUser<T>(int userKey, Func<T> operation)
    {
        if (RejectImpersonation(userKey) is { } rejected) return rejected;
        return Ok(operation());
    }
}
