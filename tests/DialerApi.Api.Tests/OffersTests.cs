using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DialerApi.Api.Auth;
using DialerApi.Api.Controllers;
using DialerApi.Api.Data;
using DialerApi.Api.Offers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace DialerApi.Api.Tests;

public sealed class OffersTests
{
    [Theory]
    [InlineData("3", true)]
    [InlineData("1", false)]
    [InlineData("2", false)]
    public async Task List_RestrictsNonAdminsToCurrentDate(string role, bool shouldFilter)
    {
        var repository = new FakeRepository();
        var controller = Controller(repository, role);

        var result = await controller.List(cancellationToken: CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
        Assert.Equal(shouldFilter, repository.ActiveOn.HasValue);
    }

    [Fact]
    public async Task Detail_HidesNonCurrentOffersFromCaller()
    {
        var repository = new FakeRepository { Record = ExpiredOffer() };
        var caller = Controller(repository, "3");
        var admin = Controller(repository, "1");

        Assert.IsType<NotFoundResult>(await caller.Get(42, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await admin.Get(42, CancellationToken.None));
    }

    [Fact]
    public async Task Detail_HidesOfferOnItsEndDateForCaller()
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(
            TimeProvider.System.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById("India Standard Time")).DateTime);
        var repository = new FakeRepository
        {
            Record = new OfferRecord(42, "CONTEST", "Ended", "EDITOR", "[]", null, null,
                null, null, today.AddDays(-1).ToDateTime(TimeOnly.MinValue),
                today.ToDateTime(TimeOnly.MinValue), DateTime.UtcNow, DateTime.UtcNow)
        };

        Assert.IsType<NotFoundResult>(await Controller(repository, "3").Get(42, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await Controller(repository, "1").Get(42, CancellationToken.None));
    }

    [Fact]
    public async Task LoginAnnouncements_UsesCurrentDateEvenForAdmin()
    {
        var repository = new FakeRepository();
        var controller = Controller(repository, "1");

        var result = await controller.LoginAnnouncements(CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
        var indiaToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(
            TimeProvider.System.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById("India Standard Time")).DateTime);
        Assert.Equal(indiaToday, repository.ActiveOn);
    }

    [Fact]
    public void AttachmentMetadata_ReadsEveryCipAdminFileAndFallsBackToLegacy()
    {
        var legacy = new StoredOfferFile("old.pdf", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.pdf", "application/pdf", 10);
        const string json = "[{\"OriginalName\":\"one.jpeg\",\"StoredName\":\"bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb.jpeg\",\"Mime\":\"image/jpeg\",\"Size\":100},{\"OriginalName\":\"two.png\",\"StoredName\":\"cccccccccccccccccccccccccccccccc.png\",\"Mime\":\"image/png\",\"Size\":200}]";

        var files = OfferAttachmentMetadata.Read(json, legacy);

        Assert.Equal(2, files.Count);
        Assert.Equal("one.jpeg", files[0].OriginalName);
        Assert.Equal("two.png", files[1].OriginalName);
        Assert.Equal(legacy, Assert.Single(OfferAttachmentMetadata.Read("not-json", legacy)));
    }

    [Fact]
    public async Task AttachmentDownload_DeniesFileNotOnOffer()
    {
        var repository = new FakeRepository
        {
            Record = new OfferRecord(42, "CONTEST", "Images", "FILE", null, "one.jpeg",
                "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb.jpeg", "image/jpeg", 100,
                new DateTime(2020, 1, 1), new DateTime(2030, 1, 1), DateTime.UtcNow, DateTime.UtcNow)
            {
                Files = [new StoredOfferFile("one.jpeg", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb.jpeg", "image/jpeg", 100)]
            }
        };

        var result = await Controller(repository, "3").DownloadAttachment(42,
            "cccccccccccccccccccccccccccccccc.png", CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public void EditorContent_RejectsMarkupAndInvalidDates()
    {
        var form = new OfferForm
        {
            OfferType = "BANK", Title = "Test", ContentMode = "EDITOR",
            ContentJson = "<script>alert(1)</script>", FromDate = "2026-12-26", ToDate = "2026-12-27"
        };
        Assert.NotNull(OfferFormValidation.Validate(form, null));

        form.ContentJson = "[{\"type\":\"p\",\"align\":\"left\",\"runs\":[{\"text\":\"Offer\"}]}]";
        form.ToDate = "2026-12-25";
        Assert.NotNull(OfferFormValidation.Validate(form, null));

        form.ToDate = "2026-12-26";
        Assert.NotNull(OfferFormValidation.Validate(form, null));

        form.ToDate = "2026-12-27";
        Assert.Null(OfferFormValidation.Validate(form, null));
    }

    [Fact]
    public void DialerToken_IncludesTheEmployeeRoleForOffersPolicy()
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "test", Audience = "test", SigningKey = "test-signing-key-with-at-least-32-bytes",
            TimeZoneId = "India Standard Time"
        });
        var employee = new EmployeeIdentity(81411, 81411, "Admin", "admin", 1, "", 2, "Admin", "", "");
        var issued = new JwtTokenService(options, TimeProvider.System).Issue(employee, "test-device");
        var token = new JwtSecurityTokenHandler().ReadJwtToken(issued.AccessToken);

        Assert.Contains(token.Claims, claim => claim.Type == ClaimTypes.Role && claim.Value == "2");
    }

    private static OffersController Controller(FakeRepository repository, string role)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, role), new Claim(JwtRegisteredClaimNames.Sub, "81411")],
            "Test", ClaimTypes.Name, ClaimTypes.Role));
        return new OffersController(repository, new FakeFiles(), Options.Create(new JwtOptions
        {
            TimeZoneId = "India Standard Time"
        }), TimeProvider.System)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = principal } }
        };
    }

    private static OfferRecord ExpiredOffer() => new(42, "BANK", "Old", "EDITOR", "[]", null, null,
        null, null, new DateTime(2020, 1, 1), new DateTime(2020, 1, 2), DateTime.UtcNow, DateTime.UtcNow);

    private sealed class FakeRepository : IOffersRepository
    {
        public DateOnly? ActiveOn { get; private set; }
        public OfferRecord? Record { get; init; }

        public Task<IReadOnlyList<OfferRecord>> ListLoginAnnouncementsAsync(DateOnly activeOn,
            CancellationToken cancellationToken)
        {
            ActiveOn = activeOn;
            return Task.FromResult<IReadOnlyList<OfferRecord>>([]);
        }

        public Task<OfferPage> ListAsync(int page, int pageSize, string? offerType, string? escapedSearch,
            DateOnly? activeOn, CancellationToken cancellationToken)
        {
            ActiveOn = activeOn;
            return Task.FromResult(new OfferPage(0, []));
        }

        public Task<OfferRecord?> FindAsync(int id, DateOnly? activeOn, CancellationToken cancellationToken)
        {
            ActiveOn = activeOn;
            var visible = activeOn is null || Record is null
                || (DateOnly.FromDateTime(Record.FromDate) <= activeOn && DateOnly.FromDateTime(Record.ToDate) > activeOn);
            return Task.FromResult(visible ? Record : null);
        }

        public Task<int> CreateAsync(OfferWrite offer, int employeeKey, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> UpdateAsync(int id, OfferWrite offer, int employeeKey, CancellationToken cancellationToken) => throw new NotImplementedException();
        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) => throw new NotImplementedException();
    }

    private sealed class FakeFiles : IOfferFileStorage
    {
        public Task<StoredOfferFile?> SaveAsync(IFormFile? file, CancellationToken cancellationToken) => throw new NotImplementedException();
        public string? Resolve(string? storedName) => null;
        public void Delete(string? storedName) { }
    }
}
