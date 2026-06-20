using System.Net;
using System.Net.Http.Json;
using ProductApi.Api.Services;

namespace ProductApi.Api.Tests;

public sealed class AuthApiTests
{
    [Fact]
    public async Task Register_WithValidPayload_ReturnsToken()
    {
        await using var factory = ProductsApiTests.CreateFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest($"user-{Guid.NewGuid():N}", "P@ssw0rd!", "Admin"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.False(string.IsNullOrWhiteSpace(auth!.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(auth.RefreshToken));
    }

    [Fact]
    public async Task Login_WithRegisteredUser_ReturnsToken()
    {
        await using var factory = ProductsApiTests.CreateFactory();
        var client = factory.CreateClient();
        var userName = $"user-{Guid.NewGuid():N}";

        await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest(userName, "P@ssw0rd!", "User"));

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(userName, "P@ssw0rd!"));

        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.False(string.IsNullOrWhiteSpace(auth!.AccessToken));
    }
}
