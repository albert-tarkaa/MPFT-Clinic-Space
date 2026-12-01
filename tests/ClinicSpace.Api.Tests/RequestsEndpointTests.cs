using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ClinicSpace.Api.Tests;

public sealed class RequestsEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // The API sends enums as names ("Submitted"), so the tests read them the same way.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static DateTimeOffset InDays(double days) => DateTimeOffset.UtcNow.AddDays(days);

    // A valid request body. Each test changes only the one thing it is about.
    private static Dictionary<string, object?> ValidBody(int buildingId) => new()
    {
        ["costCode"] = "cc-4521",
        ["budgetHolderName"] = "Bo Holder",
        ["budgetHolderEmail"] = "Bo.Holder@Example.nhs.uk",
        ["buildingId"] = buildingId,
        ["startTime"] = InDays(3),
        ["endTime"] = InDays(3).AddHours(4),
        ["sinkRequired"] = true,
        ["clinicalCouchRequired"] = false,
        ["additionalRequirements"] = "Step-free access",
        ["acceptedTerms"] = true,
    };

    private static async Task<int> AnyBuildingId(HttpClient client)
    {
        var regions = await client.GetFromJsonAsync<List<RegionDto>>("/api/regions");
        return regions!.First().Sites.First().Buildings.First().Id;
    }

    private async Task<(HttpClient Client, int BuildingId)> SignedInRequester(string email = ApiFactory.RequesterEmail)
    {
        var client = await factory.CreateSignedInClientAsync(email);
        return (client, await AnyBuildingId(client));
    }

    private static async Task<RequestDetailDto> Create(HttpClient client, Dictionary<string, object?> body)
    {
        var response = await client.PostAsJsonAsync("/api/requests", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<RequestDetailDto>(Json))!;
    }

    // ---------- Creating ----------

    [Fact]
    public async Task Create_WithValidData_Returns201_AsSubmitted_WithALocationHeader()
    {
        var (client, buildingId) = await SignedInRequester();

        var response = await client.PostAsJsonAsync("/api/requests", ValidBody(buildingId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<RequestDetailDto>(Json);
        Assert.NotNull(created);
        Assert.Equal(RequestStatusType.Submitted, created.Status);
        Assert.EndsWith($"/api/requests/{created.Id}", response.Headers.Location!.AbsolutePath);
    }

    [Fact]
    public async Task Create_TakesTheRequesterFromTheSession_NotFromTheBody()
    {
        var (client, buildingId) = await SignedInRequester();
        var body = ValidBody(buildingId);
        body["requesterId"] = 9999;   // an attempt to file the request as someone else: there is no such field, so it is ignored

        var created = await Create(client, body);

        Assert.Equal(ApiFactory.RequesterEmail, created.RequesterEmail);
    }

    [Fact]
    public async Task Create_TidiesTheCostCodeAndTheEmail()
    {
        var (client, buildingId) = await SignedInRequester();

        var created = await Create(client, ValidBody(buildingId));

        Assert.Equal("CC-4521", created.CostCode);
        Assert.Equal("bo.holder@example.nhs.uk", created.BudgetHolderEmail);
    }

    [Fact]
    public async Task Create_StoresQuotesAndHtmlExactlyAsTyped()
    {
        // Queries are parameterised, so odd characters are just data. Output encoding is the front end's job.
        var (client, buildingId) = await SignedInRequester();
        var body = ValidBody(buildingId);
        body["additionalRequirements"] = "O'Brien's step-free access; <b>x</b>";

        var created = await Create(client, body);

        Assert.Equal("O'Brien's step-free access; <b>x</b>", created.AdditionalRequirements);
    }

    [Fact]
    public async Task Create_AsAnAdmin_Returns403()
    {
        var admin = await factory.CreateSignedInClientAsync(ApiFactory.AdminEmail);
        var buildingId = await AnyBuildingId(admin);

        var response = await admin.PostAsJsonAsync("/api/requests", ValidBody(buildingId));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutSigningIn_Returns401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/requests", ValidBody(1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithAnEmptyBody_Returns400_ListingEveryMissingField()
    {
        var (client, _) = await SignedInRequester();

        var response = await client.PostAsJsonAsync("/api/requests", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        var fields = problem.Errors.Keys.Select(k => k.ToLowerInvariant()).ToList();
        Assert.Contains("costcode", fields);
        Assert.Contains("buildingid", fields);
        Assert.Contains("starttime", fields);
        Assert.Contains("sinkrequired", fields);
    }

    [Fact]
    public async Task Create_WithoutAcceptingTheTerms_Returns400()
    {
        var (client, buildingId) = await SignedInRequester();
        var body = ValidBody(buildingId);
        body["acceptedTerms"] = false;

        var response = await client.PostAsJsonAsync("/api/requests", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("budgetHolderEmail", "not-an-email")]
    [InlineData("costCode", "no spaces allowed")]
    [InlineData("costCode", "ab")]
    public async Task Create_WithAMalformedField_Returns400(string field, string value)
    {
        var (client, buildingId) = await SignedInRequester();
        var body = ValidBody(buildingId);
        body[field] = value;

        var response = await client.PostAsJsonAsync("/api/requests", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithAStartInThePast_Returns400()
    {
        var (client, buildingId) = await SignedInRequester();
        var body = ValidBody(buildingId);
        body["startTime"] = InDays(-1);
        body["endTime"] = InDays(-1).AddHours(2);

        var response = await client.PostAsJsonAsync("/api/requests", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("StartTime", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Create_WithAnEndBeforeTheStart_Returns400()
    {
        var (client, buildingId) = await SignedInRequester();
        var body = ValidBody(buildingId);
        body["endTime"] = InDays(3).AddHours(-1);

        var response = await client.PostAsJsonAsync("/api/requests", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("EndTime", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Create_WithABuildingThatDoesNotExist_Returns400()
    {
        var (client, _) = await SignedInRequester();

        var response = await client.PostAsJsonAsync("/api/requests", ValidBody(buildingId: 999_999));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("BuildingId", problem!.Errors.Keys);
    }

    //Reading 

    [Fact]
    public async Task Mine_ListsOnlyMyRequests_NewestFirst()
    {
        // Own API instance so other tests' requests cannot appear in this list.
        using var own = new ApiFactory();
        var me = await own.CreateSignedInClientAsync(ApiFactory.RequesterEmail);
        var other = await own.CreateSignedInClientAsync(ApiFactory.OtherRequesterEmail);
        var buildingId = await AnyBuildingId(me);

        var first = await Create(me, ValidBody(buildingId));
        await Task.Delay(1100);   // created-at has one-second precision, so wait to get a distinct "newest"
        var second = await Create(me, ValidBody(buildingId));
        await Create(other, ValidBody(buildingId));

        var page = await me.GetFromJsonAsync<PagedResult<RequestSummaryDto>>("/api/requests/mine", Json);

        Assert.NotNull(page);
        Assert.Equal(2, page.Total);
        Assert.Equal([second.Id, first.Id], page.Items.Select(r => r.Id));
    }

    [Fact]
    public async Task Mine_AsAnAdmin_Returns403()
    {
        var admin = await factory.CreateSignedInClientAsync(ApiFactory.AdminEmail);

        var response = await admin.GetAsync("/api/requests/mine");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Mine_WithoutSigningIn_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/requests/mine");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_MyOwnRequest_ReturnsItInFull()
    {
        var (client, buildingId) = await SignedInRequester();
        var created = await Create(client, ValidBody(buildingId));

        var fetched = await client.GetFromJsonAsync<RequestDetailDto>($"/api/requests/{created.Id}", Json);

        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched.Id);
        Assert.Equal("Bo Holder", fetched.BudgetHolderName);
        Assert.True(fetched.SinkRequired);
        Assert.False(fetched.ClinicalCouchRequired);
    }

    [Fact]
    public async Task Get_SomeoneElsesRequest_Returns404_NotForbidden()
    {
        // 403 would confirm that the ID exists. 404 tells a snooper nothing.
        var (owner, buildingId) = await SignedInRequester();
        var created = await Create(owner, ValidBody(buildingId));
        var other = await factory.CreateSignedInClientAsync(ApiFactory.OtherRequesterEmail);

        var response = await other.GetAsync($"/api/requests/{created.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Get_AsAnAdmin_CanReadAnyRequest()
    {
        var (owner, buildingId) = await SignedInRequester();
        var created = await Create(owner, ValidBody(buildingId));
        var admin = await factory.CreateSignedInClientAsync(ApiFactory.AdminEmail);

        var response = await admin.GetAsync($"/api/requests/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_ARequestThatDoesNotExist_Returns404()
    {
        var (client, _) = await SignedInRequester();

        var response = await client.GetAsync("/api/requests/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}