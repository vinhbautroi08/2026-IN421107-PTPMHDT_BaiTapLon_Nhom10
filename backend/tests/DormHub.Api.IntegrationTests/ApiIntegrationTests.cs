using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Xunit;

namespace DormHub.Api.IntegrationTests;

// Cần Docker đang chạy
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder().WithImage("postgres:17").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", _db.GetConnectionString());
    }

    public Task InitializeAsync() => _db.StartAsync();
    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }
}

public class ApiIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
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

    private static async Task<string> ErrorCode(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString()!;

    [Fact]
    public async Task GateFlow_WhenScannedTerminatedAndRestored_EnforcesRules()
    {
        var student = await LoginAs("student");
        var guard = await LoginAs("guard");
        var admin = await LoginAs("admin");

        var pass = await student.GetFromJsonAsync<JsonElement>("/api/v1/gate-passes/my-qr");
        var body = new { token = pass.GetProperty("token").GetString(), direction = "In" };

        (await guard.PostAsJsonAsync("/api/v1/gate-passes/scan", body)).StatusCode.Should().Be(HttpStatusCode.OK);

        var again = await guard.PostAsJsonAsync("/api/v1/gate-passes/scan", body);
        again.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await ErrorCode(again)).Should().Be("QR_PASSBACK_VIOLATION");

        (await admin.PostAsync("/api/v1/dev/contract/transfer", null)).EnsureSuccessStatusCode();
        var old = await guard.PostAsJsonAsync("/api/v1/gate-passes/scan", body);
        old.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ErrorCode(old)).Should().Be("QR_EXPIRED_OR_REVOKED");

        (await admin.PostAsync("/api/v1/dev/contract/renew", null)).EnsureSuccessStatusCode();
        var summary = await admin.GetFromJsonAsync<JsonElement>("/api/v1/dashboard/summary");
        summary.GetProperty("totalCapacity").GetInt32().Should().Be(10);
        var logs = await student.GetFromJsonAsync<JsonElement>("/api/v1/gate-passes/logs");
        logs.GetProperty("total").GetInt32().Should().Be(1);

        (await admin.PostAsync("/api/v1/dev/contract/terminate", null)).EnsureSuccessStatusCode();
        (await student.GetAsync("/api/v1/gate-passes/my-qr")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await admin.PostAsync("/api/v1/dev/contract/restore", null)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Dashboard_WhenCalledByStudent_ReturnsForbidden()
    {
        var student = await LoginAs("student");
        (await student.GetAsync("/api/v1/dashboard/summary")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
