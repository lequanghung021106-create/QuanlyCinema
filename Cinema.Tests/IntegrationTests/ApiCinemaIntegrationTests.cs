using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Cinema.Tests.IntegrationTests;

public class ApiCinemaIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _apiKey;
    private readonly IConfiguration _configuration;

    public ApiCinemaIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _configuration = _factory.Services.GetRequiredService<IConfiguration>();
        _apiKey = _configuration["ApiKey"] ?? "123456";
    }

    [Fact]
    public async Task GetHealth_WithoutApiKeyOrJwt_Returns200OkWithHealthyJson()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var doc = JsonDocument.Parse(body);
        Assert.Equal("Healthy", doc.RootElement.GetProperty("status").GetString());
        Assert.False(string.IsNullOrWhiteSpace(doc.RootElement.GetProperty("timestampUtc").GetString()));
    }

    [Fact]
    public async Task GetProtectedApi_MissingApiKey_Returns401Unauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/Phim");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("ApiKey", body);
    }

    [Fact]
    public async Task GetAdminEndpoint_WithoutJwt_Returns401Unauthorized()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("ApiKey", _apiKey);

        var response = await client.GetAsync("/api/NguoiDung");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAdminEndpoint_WithCustomerJwt_Returns403Forbidden()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("ApiKey", _apiKey);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", GenerateTestToken("Customer"));

        var response = await client.GetAsync("/api/NguoiDung");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private string GenerateTestToken(string role)
    {
        var keyStr = _configuration["Jwt:Key"] ?? "SecretKeyMacDinhDaiHon32KyTu123456789";
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyStr));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "99"),
            new Claim(ClaimTypes.Email, "testuser@gmail.com"),
            new Claim(ClaimTypes.Role, role)
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
