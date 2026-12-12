using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EHealth.Lab.Api.Tests.Helpers;
using EHealth.Lab.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EHealth.Lab.Api.Tests;

public class AuthEndpointsTests : IDisposable
{
    private readonly TestFactory _factory = new();
    private readonly HttpClient _client;

    public AuthEndpointsTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose() => _factory.Dispose();

    private Task<HttpResponseMessage> Login(string? login, string? password) =>
        _client.PostAsJsonAsync("/auth/login", new { login, password });

    [Fact]
    public async Task RightCredentials_GiveATokenForTheStaffMember()
    {
        var response = await Login("d.clark", "demo");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Bearer", body.GetProperty("tokenType").GetString());
        Assert.Equal(30 * 60, body.GetProperty("expiresIn").GetInt32());
        Assert.Equal("Clark", body.GetProperty("staff").GetProperty("lastName").GetString());
        var token = new JsonWebToken(body.GetProperty("accessToken").GetString());
        Assert.Equal("00000000-0000-0000-0003-000000000002", token.Subject);
        Assert.Equal(UiAccessToken.Issuer, token.Issuer);
        Assert.Equal([UiAccessToken.Audience], token.Audiences);
        Assert.Equal("at+jwt", token.Typ);
        Assert.Equal("ES256", token.Alg);
    }

    [Fact]
    public async Task WrongPassword_IsUnauthorized()
    {
        var response = await Login("d.clark", "wrong");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("invalid_credentials",
            (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
    }

    [Fact]
    public async Task UnknownLogin_IsUnauthorized()
    {
        var response = await Login("nobody", "demo");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MissingCredentials_AreUnauthorized()
    {
        var response = await Login(null, null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public void CredentialsAreKeptApartFromTheStaff_OnePerSeededStaffMember()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var credentials = db.LabStaffCredentials.ToList();
        Assert.Equal(2, db.LabStaff.Count());
        Assert.Equal(db.LabStaff.Select(s => s.Id).OrderBy(id => id), credentials.Select(c => c.StaffId).OrderBy(id => id));
        Assert.All(credentials, c => Assert.NotEqual("demo", c.PasswordHash));
    }

    [Fact]
    public async Task InternalEndpoints_WithoutToken_AreUnauthorized()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/results")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PostAsJsonAsync("/api/results", new { })).StatusCode);
    }

    [Fact]
    public async Task InternalEndpoints_WithAForgedToken_AreUnauthorized()
    {
        var token = (await (await Login("e.brown", "demo")).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("accessToken").GetString()!;
        var forged = token[..token.LastIndexOf('.')] + "." + Base64UrlEncoder.Encode(new byte[64]);
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/results");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", forged);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task InternalEndpoints_WithTheToken_Work()
    {
        var response = await _factory.CreateSignedInClient("d.clark").GetAsync("/api/results");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
