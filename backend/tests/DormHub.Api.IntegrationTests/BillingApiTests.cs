using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace DormHub.Api.IntegrationTests;

// Dùng ApiFactory của TV4 (cần Docker đang chạy và tài khoản mẫu của TV1).
public class BillingApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> LoginAs(string user)
    {
        var client = factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/v1/auth/login", new { username = user, password = "123456" });
        res.EnsureSuccessStatusCode();
        var json = await res.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", json.GetProperty("accessToken").GetString());
        return client;
    }

    private static object Reading(string month) =>
        new { roomId = Guid.NewGuid(), billingMonth = month, electricNewIndex = 10, waterNewIndex = 1 };

    [Fact]
    public async Task RecordReading_WithoutToken_Returns401()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/v1/utility-readings", Reading("2026-02"));
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RecordReading_AsStudent_Returns403()
    {
        var student = await LoginAs("student");
        var res = await student.PostAsJsonAsync("/api/v1/utility-readings", Reading("2026-02"));
        res.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task RecordReading_WithBadMonth_Returns400()
    {
        var admin = await LoginAs("admin");
        var res = await admin.PostAsJsonAsync("/api/v1/utility-readings", Reading("02/2026"));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetBill_UnknownId_Returns404()
    {
        var admin = await LoginAs("admin");
        var res = await admin.GetAsync($"/api/v1/utility-bills/{Guid.NewGuid()}");
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
