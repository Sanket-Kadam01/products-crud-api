using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;
using Application.DTOs;
using Application.Common;

namespace API.Tests.Integration;

public class ProductsApiIntegrationTests : IClassFixture<CustomWebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ProductsApiIntegrationTests(CustomWebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetProducts_Should_Return_401Unauthorized_When_No_Token()
    {
        // Act
        var response = await _client.GetAsync("/api/v1.0/products");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Complete_Authentication_And_Product_Authorization_Flow()
    {
        // 1. Register a standard read-only User
        var registerUserDto = new RegisterDto
        {
            Username = "user_test",
            Password = "Password123!",
            Role = "User"
        };
        var registerUserResponse = await _client.PostAsJsonAsync("/api/v1.0/auth/register", registerUserDto);
        Assert.Equal(HttpStatusCode.OK, registerUserResponse.StatusCode);

        var userAuth = await registerUserResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(userAuth);

        // 2. Fetch products list with standard User token (Should succeed - 200 OK)
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userAuth.Token);
        var getProductsResponse = await _client.GetAsync("/api/v1.0/products");
        Assert.Equal(HttpStatusCode.OK, getProductsResponse.StatusCode);

        // 3. Attempt to create a product with standard User token (Should be blocked - 403 Forbidden)
        var createProductDto = new CreateProductDto
        {
            ProductName = "Inaccessible Product"
        };
        var createBlockedResponse = await _client.PostAsJsonAsync("/api/v1.0/products", createProductDto);
        Assert.Equal(HttpStatusCode.Forbidden, createBlockedResponse.StatusCode);

        // 4. Register an Admin user
        var registerAdminDto = new RegisterDto
        {
            Username = "admin_test",
            Password = "Password123!",
            Role = "Admin"
        };
        var registerAdminResponse = await _client.PostAsJsonAsync("/api/v1.0/auth/register", registerAdminDto);
        Assert.Equal(HttpStatusCode.OK, registerAdminResponse.StatusCode);

        var adminAuth = await registerAdminResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(adminAuth);

        // 5. Create a product with Admin token (Should succeed - 201 Created)
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.Token);
        var createSuccessResponse = await _client.PostAsJsonAsync("/api/v1.0/products", createProductDto);
        Assert.Equal(HttpStatusCode.Created, createSuccessResponse.StatusCode);
    }
}
