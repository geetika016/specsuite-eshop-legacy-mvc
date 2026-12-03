using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace eShopModernized.Tests;

/// <summary>
/// Legacy-parity tests derived from specs/001-legacy-parity/spec.md (FR-001..FR-010) and the
/// recovered spec (spec/spec.yaml). Each test names the requirement it proves.
/// </summary>
public class ParityTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ParityTests(CustomWebApplicationFactory factory) => _factory = factory;

    private HttpClient Client() => _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    [Fact] // FR-001
    public async Task Seed_matches_legacy_preconfigured_catalog()
    {
        var client = Client();
        var page = await client.GetStringAsync("/Catalog/Index?pageSize=20&pageIndex=0");
        Assert.Contains(".NET Bot Black Hoodie", page);
        Assert.Contains("Prism White TShirt", page);
        Assert.Equal(12, Regex.Matches(page, "/Catalog/Edit/\\d+").Count);

        using var brands = JsonDocument.Parse(await client.GetStringAsync("/api/brands"));
        var names = brands.RootElement.EnumerateArray().Select(b => b.GetProperty("brand").GetString()).ToArray();
        Assert.Equal(new[] { "Azure", ".NET", "Visual Studio", "SQL Server", "Other" }, names);

        var create = await client.GetStringAsync("/Catalog/Create");
        foreach (var type in new[] { "Mug", "T-Shirt", "Sheet", "USB Memory Stick" })
        {
            Assert.Contains(type, create);
        }
    }

    [Fact] // FR-001, FR-006
    public async Task Details_shows_item_1_with_two_decimal_price()
    {
        var html = await Client().GetStringAsync("/Catalog/Details/1");
        Assert.Contains(".NET Bot Black Hoodie", html);
        Assert.Matches("19[\\.,]50", html);
    }

    [Fact] // FR-002 (no special-casing, constitution III)
    public async Task Picture_for_item_1_is_the_legacy_image()
    {
        var response = await Client().GetAsync("/items/1/pic");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 100_000, $"expected the real legacy 1.png, got {bytes.Length} bytes");
    }

    [Fact] // FR-003
    public async Task Web_api_uses_legacy_api_prefix()
    {
        var client = Client();
        using var brands = JsonDocument.Parse(await client.GetStringAsync("/api/brands"));
        Assert.Equal(5, brands.RootElement.GetArrayLength());
        Assert.Contains(".NET", await client.GetStringAsync("/api/brands/2"));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/brands/999")).StatusCode);

        var files = await client.GetAsync("/api/files");
        Assert.Equal(HttpStatusCode.OK, files.StatusCode);
        Assert.Equal("application/octet-stream", files.Content.Headers.ContentType?.MediaType);
    }

    [Theory] // FR-004, FR-005, FR-010
    [InlineData("/webapi/brands")]
    [InlineData("/webapi/files")]
    [InlineData("/__debug/catalog-items")]
    [InlineData("/__debug/pic/1")]
    [InlineData("/api")]
    public async Task Routes_the_legacy_app_does_not_have_return_404(string path)
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Client().GetAsync(path)).StatusCode);
    }

    [Fact] // FR-003a (approved deviation D-1)
    public async Task Deleting_a_brand_in_use_is_refused_with_409()
    {
        var client = Client();
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync("/api/brands/2")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/brands/2")).StatusCode);
    }

    [Fact] // FR-003a (approved deviation D-1); isolated app instance because it mutates data
    public async Task Deleting_an_unused_brand_removes_it()
    {
        await using var isolated = new CustomWebApplicationFactory();
        var client = isolated.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync("/api/brands/4")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/brands/4")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/api/brands/999")).StatusCode);
    }

    [Fact] // FR-007
    public async Task List_has_legacy_pager()
    {
        var html = await Client().GetStringAsync("/Catalog/Index?pageSize=10&pageIndex=0");
        Assert.Matches(">\\s*Next\\s*<", html);
        Assert.Matches(">\\s*Previous\\s*<", html);
        Assert.Contains("Showing 10 of 12 products - Page 1 - 2", html);
    }

    [Theory] // FR-008
    [InlineData("12.345")]
    [InlineData("-1")]
    [InlineData("1000001")]
    public async Task Invalid_price_is_rejected(string price)
    {
        var client = Client();
        var form = await client.GetStringAsync("/Catalog/Create");
        var token = Regex.Match(form, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        var response = await client.PostAsync("/Catalog/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["Name"] = "Validation probe", ["Description"] = "d",
            ["Price"] = price, ["PictureFileName"] = "dummy.png", ["CatalogBrandId"] = "2", ["CatalogTypeId"] = "2",
            ["AvailableStock"] = "1", ["RestockThreshold"] = "0", ["MaxStockThreshold"] = "1", ["OnReorder"] = "false",
        }));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode); // form re-rendered, not redirected
    }
}
