using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Domain;

namespace ClinicSpace.Api.Tests;

public sealed class AdminRequestsEndpointTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static DateTimeOffset InDays(double days) => DateTimeOffset.UtcNow.AddDays(days);

    private static async Task<int> AnyBuildingId(HttpClient client)
    {
        var regions = await client.GetFromJsonAsync<List<RegionDto>>("/api/regions");
        return regions!.First().Sites.First().Buildings.First().Id;
    }

    private static async Task<RequestDetailDto> Submit(HttpClient requester, int buildingId, double startInDays = 3)
    {
        var response = await requester.PostAsJsonAsync("/api/requests", new
        {
            costCode = "CC-4521",
            budgetHolderName = "Bo Holder",
            budgetHolderEmail = "bo.holder@example.nhs.uk",
            buildingId,
            startTime = InDays(startInDays),
            endTime = InDays(startInDays).AddHours(4),
            sinkRequired = true,
            clinicalCouchRequired = false,
            acceptedTerms = true,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<RequestDetailDto>(Json))!;
    }

    private static Task<HttpResponseMessage> Decide(HttpClient client, int id, string decision) =>
        client.PostAsJsonAsync($"/api/requests/{id}/decision", new { decision });

    // Each test gets its own API instance, so counts are never affected by other tests.
    private sealed record Setup(ApiFactory Api, HttpClient Requester, HttpClient Admin, int BuildingId);

    private static async Task<Setup> Start()
    {
        var api = new ApiFactory();
        var requester = await api.CreateSignedInClientAsync(ApiFactory.RequesterEmail);
        var admin = await api.CreateSignedInClientAsync(ApiFactory.AdminEmail);
        return new Setup(api, requester, admin, await AnyBuildingId(requester));
    }

    //Admin list

    [Fact]
    public async Task List_AsAdmin_ShowsEveryonesRequests()
    {
        var s = await Start();
        var other = await s.Api.CreateSignedInClientAsync(ApiFactory.OtherRequesterEmail);
        await Submit(s.Requester, s.BuildingId);
        await Submit(other, s.BuildingId);

        var page = await s.Admin.GetFromJsonAsync<PagedResult<RequestSummaryDto>>("/api/requests", Json);

        Assert.Equal(2, page!.Total);
        Assert.Equal(["Riley Requester", "Sam Other"], page.Items.Select(r => r.RequesterName).Order());
    }

    [Fact]
    public async Task List_AsRequester_Returns403()
    {
        var s = await Start();

        var response = await s.Requester.GetAsync("/api/requests");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task List_WithoutSigningIn_Returns401()
    {
        var s = await Start();

        var response = await s.Api.CreateClient().GetAsync("/api/requests");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_FiltersByStatus()
    {
        var s = await Start();
        var a = await Submit(s.Requester, s.BuildingId);
        var b = await Submit(s.Requester, s.BuildingId);
        await Decide(s.Admin, a.Id, "Accepted");

        var submitted = await s.Admin.GetFromJsonAsync<PagedResult<RequestSummaryDto>>("/api/requests?status=Submitted", Json);
        var accepted = await s.Admin.GetFromJsonAsync<PagedResult<RequestSummaryDto>>("/api/requests?status=Accepted", Json);

        Assert.Equal([b.Id], submitted!.Items.Select(r => r.Id));
        Assert.Equal([a.Id], accepted!.Items.Select(r => r.Id));
    }

    [Fact]
    public async Task List_SortsByStartTime_BothDirections()
    {
        var s = await Start();
        var later = await Submit(s.Requester, s.BuildingId, startInDays: 10);
        var sooner = await Submit(s.Requester, s.BuildingId, startInDays: 2);

        var asc = await s.Admin.GetFromJsonAsync<PagedResult<RequestSummaryDto>>("/api/requests?sort=start&desc=false", Json);
        var desc = await s.Admin.GetFromJsonAsync<PagedResult<RequestSummaryDto>>("/api/requests?sort=start&desc=true", Json);

        Assert.Equal([sooner.Id, later.Id], asc!.Items.Select(r => r.Id));
        Assert.Equal([later.Id, sooner.Id], desc!.Items.Select(r => r.Id));
    }

    [Fact]
    public async Task List_WithAnUnknownSortColumn_Returns400()
    {
        var s = await Start();

        var response = await s.Admin.GetAsync("/api/requests?sort=passwordHash");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_PagesTheResults_AndClampsAHugePageSize()
    {
        var s = await Start();
        for (var i = 0; i < 3; i++) await Submit(s.Requester, s.BuildingId);

        var first = await s.Admin.GetFromJsonAsync<PagedResult<RequestSummaryDto>>("/api/requests?page=1&pageSize=2", Json);
        var second = await s.Admin.GetFromJsonAsync<PagedResult<RequestSummaryDto>>("/api/requests?page=2&pageSize=2", Json);
        var huge = await s.Admin.GetFromJsonAsync<PagedResult<RequestSummaryDto>>("/api/requests?pageSize=100000", Json);

        Assert.Equal(3, first!.Total);
        Assert.Equal(2, first.Items.Count);
        Assert.Single(second!.Items);
        Assert.Equal(100, huge!.PageSize);
        Assert.Empty(first.Items.Select(r => r.Id).Intersect(second.Items.Select(r => r.Id)));
    }

    // Decisions

    [Theory]
    [InlineData("Accepted")]
    [InlineData("Rejected")]
    public async Task Decide_AsAdmin_SetsTheStatus_AndRecordsWhoAndWhen(string decision)
    {
        var s = await Start();
        var created = await Submit(s.Requester, s.BuildingId);

        var response = await Decide(s.Admin, created.Id, decision);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var decided = await response.Content.ReadFromJsonAsync<RequestDetailDto>(Json);
        Assert.Equal(Enum.Parse<RequestStatusType>(decision), decided!.Status);
        Assert.Equal("Pat Admin", decided.ReviewedByName);
        Assert.NotNull(decided.ReviewedAtUtc);
        // And it is saved: the requester sees the new status.
        var mine = await s.Requester.GetFromJsonAsync<RequestDetailDto>($"/api/requests/{created.Id}", Json);
        Assert.Equal(decided.Status, mine!.Status);
    }

    [Fact]
    public async Task Decide_AsRequester_Returns403_AndChangesNothing()
    {
        var s = await Start();
        var created = await Submit(s.Requester, s.BuildingId);

        var response = await Decide(s.Requester, created.Id, "Accepted");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var still = await s.Requester.GetFromJsonAsync<RequestDetailDto>($"/api/requests/{created.Id}", Json);
        Assert.Equal(RequestStatusType.Submitted, still!.Status);
    }

    [Fact]
    public async Task Decide_WithoutSigningIn_Returns401()
    {
        var s = await Start();

        var response = await Decide(s.Api.CreateClient(), 1, "Accepted");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("Submitted")]   // a real status, but not a decision
    [InlineData("Bogus")]       // not a status at all
    public async Task Decide_WithAnInvalidDecision_Returns400(string decision)
    {
        var s = await Start();
        var created = await Submit(s.Requester, s.BuildingId);

        var response = await Decide(s.Admin, created.Id, decision);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Decide_WithAnEmptyBody_Returns400()
    {
        var s = await Start();
        var created = await Submit(s.Requester, s.BuildingId);

        var response = await s.Admin.PostAsJsonAsync($"/api/requests/{created.Id}/decision", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Decide_OnARequestThatDoesNotExist_Returns404()
    {
        var s = await Start();

        var response = await Decide(s.Admin, 999_999, "Accepted");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Decide_Twice_Returns409_AndKeepsTheFirstDecision()
    {
        var s = await Start();
        var created = await Submit(s.Requester, s.BuildingId);
        await Decide(s.Admin, created.Id, "Accepted");

        var second = await Decide(s.Admin, created.Id, "Rejected");

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var still = await s.Requester.GetFromJsonAsync<RequestDetailDto>($"/api/requests/{created.Id}", Json);
        Assert.Equal(RequestStatusType.Accepted, still!.Status);
        Assert.Single(s.Api.Email.Sent);   // and the requester was not emailed a second, contradictory message
    }

    // Email

    [Fact]
    public async Task Decide_EmailsTheRequester_WithTheOutcome()
    {
        var s = await Start();
        var created = await Submit(s.Requester, s.BuildingId);

        await Decide(s.Admin, created.Id, "Rejected");

        var mail = Assert.Single(s.Api.Email.Sent);
        Assert.Equal(ApiFactory.RequesterEmail, mail.To);
        Assert.Contains("rejected", mail.Subject);
        Assert.Contains("Riley Requester", mail.Body);
    }

    [Fact]
    public async Task Decide_WhenTheEmailFails_StillSavesTheDecision_AndReturns200()
    {
        var s = await Start();
        s.Api.Email.Fail = true;
        var created = await Submit(s.Requester, s.BuildingId);

        var response = await Decide(s.Admin, created.Id, "Accepted");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var saved = await s.Requester.GetFromJsonAsync<RequestDetailDto>($"/api/requests/{created.Id}", Json);
        Assert.Equal(RequestStatusType.Accepted, saved!.Status);
    }

    [Fact]
    public async Task Decide_WhenRefused_SendsNoEmail()
    {
        var s = await Start();
        var created = await Submit(s.Requester, s.BuildingId);

        await Decide(s.Requester, created.Id, "Accepted");   // 403
        await Decide(s.Admin, created.Id, "Submitted");      // 400

        Assert.Empty(s.Api.Email.Sent);
    }
}