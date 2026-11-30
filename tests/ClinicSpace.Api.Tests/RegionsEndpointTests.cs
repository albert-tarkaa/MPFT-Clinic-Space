using System.Net;
using System.Net.Http.Json;
using ClinicSpace.Api.Contracts;

namespace ClinicSpace.Api.Tests;

// IClassFixture: xUnit builds one ApiFactory (one running API) and shares it with every test in the class.
public sealed class RegionsEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    
    [Fact]
    public async Task GetAll_ReturnsOk_WithTheWholeTree()
    {
        var client = await factory.CreateSignedInClientAsync();
        var response = await client.GetAsync("/api/regions");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var regions = await response.Content.ReadFromJsonAsync<List<RegionDto>>();
        Assert.NotNull(regions);
        Assert.Equal(2, regions.Count);
        Assert.Equal(3, regions.Sum(r => r.Sites.Count));   // Staffordshire has 2 sites, Derbyshire 1
        Assert.Equal(4, regions.SelectMany(r => r.Sites).Sum(s => s.Buildings.Count));
    }

    [Fact]
    public async Task GetAll_SortsRegionsSitesAndBuildingsByName()
    {
        var client = await factory.CreateSignedInClientAsync();
        var regions = await client.GetFromJsonAsync<List<RegionDto>>("/api/regions");

        Assert.NotNull(regions);
        Assert.Equal(["Derbyshire", "Staffordshire"], regions.Select(r => r.Name));

        var staffordshire = regions.Single(r => r.Name == "Staffordshire");
        Assert.Equal(["Cannock Campus", "Stafford Hub"], staffordshire.Sites.Select(s => s.Name));

        var staffordHub = staffordshire.Sites.Single(s => s.Name == "Stafford Hub");
        Assert.Equal(["Alder House", "Birch House"], staffordHub.Buildings.Select(b => b.Name));
    }

    [Fact]
    public async Task GetAll_UsesCamelCaseJsonNames()
    {
        var client = await factory.CreateSignedInClientAsync();
        var json = await client.GetStringAsync("/api/regions");

        Assert.Contains("\"sites\"", json);
        Assert.Contains("\"buildings\"", json);
        Assert.DoesNotContain("\"Sites\"", json);
    }

    [Fact]
    public async Task GetAll_WithoutSigningIn_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/regions");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
