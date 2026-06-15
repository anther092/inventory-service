using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using WarehouseLeftoversWeb.Domain;
using WarehouseLeftoversWeb.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace WarehouseLeftoversWeb.Tests;

public class ConcurrentReserveTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ConcurrentReserveTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Reserve_When100RequestsForLastItem_OnlyOneSucceeds()
    {
        // Arrange: создаём товар с остатком ровно 1
        var productId = Guid.NewGuid();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WarehouseDbContext>();
            db.Products.Add(new Product
            {
                Id = productId,
                Sku = $"RACE-{productId}",
                Name = "Last item",
                TotalQuantity = 1,
                ReservedQuantity = 0
            });
            await db.SaveChangesAsync();
        }

        // Act: 100 запросов на резерв 1 штуки — одновременно
        var tasks = new List<Task<HttpResponseMessage>>();
        for (int i = 0; i < 100; i++)
        {
            var client = _factory.CreateClient();
            tasks.Add(client.PostAsJsonAsync(
                $"/products/{productId}/reserve",
                new { quantity = 1 }));
        }

        var responses = await Task.WhenAll(tasks);

        // Assert
        var successCount = responses.Count(r => r.IsSuccessStatusCode);
        Assert.Equal(1, successCount);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WarehouseDbContext>();
            var product = await db.Products.FirstAsync(p => p.Id == productId);
            Assert.Equal(1, product.ReservedQuantity); // не 2, не 50!
        }
    }
}