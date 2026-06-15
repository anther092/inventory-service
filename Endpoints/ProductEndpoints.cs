using Microsoft.EntityFrameworkCore;
using WarehouseLeftoversWeb.Contracts;
using WarehouseLeftoversWeb.Domain;
using WarehouseLeftoversWeb.Infrastructure;

namespace WarehouseLeftoversWeb.Endpoints;

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/products");

        // CREATE
        group.MapPost("/", async (CreateProductRequest request, WarehouseDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.Sku) || string.IsNullOrWhiteSpace(request.Name))
                return Results.BadRequest("Sku и Name обязательны.");
            if (request.TotalQuantity < 0)
                return Results.BadRequest("TotalQuantity не может быть отрицательным.");

            var exists = await db.Products.AnyAsync(p => p.Sku == request.Sku);
            if (exists)
                return Results.Conflict($"Товар с артикулом '{request.Sku}' уже существует.");

            var product = new Product
            {
                Id = Guid.NewGuid(),
                Sku = request.Sku,
                Name = request.Name,
                TotalQuantity = request.TotalQuantity,
                ReservedQuantity = 0
            };

            db.Products.Add(product);
            await db.SaveChangesAsync();

            return Results.Created($"/products/{product.Id}", ToResponse(product));
        });

        // READ ALL 
        group.MapGet("/", async (WarehouseDbContext db) =>
        {
            var products = await db.Products.AsNoTracking().ToListAsync();
            return Results.Ok(products.Select(ToResponse).ToList());
        });

        // READ ONE
        group.MapGet("/{id:guid}", async (Guid id, WarehouseDbContext db) =>
        {
            var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            return product is null ? Results.NotFound() : Results.Ok(ToResponse(product));
        });

        // UPDATE 
        group.MapPut("/{id:guid}", async (Guid id, UpdateProductRequest request, WarehouseDbContext db) =>
        {
            var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product is null)
                return Results.NotFound();

            product.Name = request.Name;
            product.TotalQuantity = request.TotalQuantity;

            await db.SaveChangesAsync();
            return Results.Ok(ToResponse(product));
        });

        // DELETE 
        group.MapDelete("/{id:guid}", async (Guid id, WarehouseDbContext db) =>
        {
            var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product is null)
                return Results.NotFound();

            db.Products.Remove(product);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
        
        // RESERVE 
        group.MapPost("/{id:guid}/reserve", async (Guid id, ReserveRequest request, WarehouseDbContext db) =>
        {
            if (request.Quantity <= 0)
                return Results.BadRequest("Quantity должен быть положительным.");

            await using var transaction = await db.Database.BeginTransactionAsync();

            var product = await db.Products
                .FromSqlInterpolated(
                    $@"SELECT * FROM ""Products"" WHERE ""Id"" = {id} FOR UPDATE")
                .FirstOrDefaultAsync();

            if (product is null)
                return Results.NotFound();

            var reserved = product.TryReserve(request.Quantity);
            if (!reserved)
            {
                await transaction.RollbackAsync();
                return Results.Conflict(
                    $"Недостаточно товара. Доступно: {product.AvailableQuantity}.");
            }

            await db.SaveChangesAsync();
            await transaction.CommitAsync();   // снимаем замок
            return Results.Ok(ToResponse(product));
        });

        // RELEASE
        group.MapPost("/{id:guid}/release", async (Guid id, ReserveRequest request, WarehouseDbContext db) =>
        {
            if (request.Quantity <= 0)
                return Results.BadRequest("Quantity должен быть положительным.");

            var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product is null)
                return Results.NotFound();

            try
            {
                product.Release(request.Quantity);
            }
            catch (InvalidOperationException ex)
            {
                return Results.Conflict(ex.Message);
            }

            await db.SaveChangesAsync();
            return Results.Ok(ToResponse(product));
        });
    }

    private static ProductResponse ToResponse(Product p) =>
        new(p.Id, p.Sku, p.Name, p.TotalQuantity, p.ReservedQuantity, p.AvailableQuantity);
}