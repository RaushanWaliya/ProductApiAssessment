using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProductApi.Api.Services;
using ProductApi.Application.DTOs;
using ProductApi.Infrastructure.Data;

namespace ProductApi.Api.Tests;

public sealed class ProductsApiTests
{
    [Fact]
    public async Task GetProducts_ReturnsPagedResult()
    {
        await using var factory = CreateFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/products");

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<PagedResult<ProductListItemDto>>();
        Assert.NotNull(result);
        Assert.Equal(1, result!.PageNumber);
    }

    [Fact]
    public async Task CreateProduct_RequiresAuthentication()
    {
        await using var factory = CreateFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/products", new CreateProductRequest("Mouse", null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_WithAdminToken_ReturnsCreated()
    {
        await using var factory = CreateFactory();
        var client = factory.CreateClient();
        var tokenService = factory.Services.GetRequiredService<ITokenService>();
        var auth = tokenService.IssueToken("integration-admin", "Admin");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var response = await client.PostAsJsonAsync(
            "/api/v1/products",
            new CreateProductRequest("Monitor", new[] { new CreateItemRequest(2) }));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<ProductDto>();
        Assert.Equal("Monitor", product!.ProductName);
        Assert.Equal(2, product.TotalQuantity);
    }

    public static WebApplicationFactory<Program> CreateFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(service =>
                        service.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));

                    if (descriptor is not null)
                    {
                        services.Remove(descriptor);
                    }

                    services.AddDbContext<ApplicationDbContext>(options =>
                        options.UseInMemoryDatabase($"ProductApiTests-{Guid.NewGuid()}"));
                });
            });
    }
}
