using WarehouseLeftoversWeb.Domain;
using Xunit;

namespace WarehouseLeftoversWeb.Tests;

public class ProductTests
{
    // Helper: creates an in-memory product for tests. No database involved.
    private static Product CreateProduct(int total, int reserved = 0) =>
        new()
        {
            Id = Guid.NewGuid(),
            Sku = "TEST-SKU",
            Name = "Test product",
            TotalQuantity = total,
            ReservedQuantity = reserved
        };

    // ---------- TryReserve ----------

    [Fact]
    public void TryReserve_WhenEnoughStock_ReservesAndReturnsTrue()
    {
        // Arrange
        var product = CreateProduct(total: 10);

        // Act
        var result = product.TryReserve(7);

        // Assert
        Assert.True(result);
        Assert.Equal(7, product.ReservedQuantity);
        Assert.Equal(3, product.AvailableQuantity);
    }

    [Fact]
    public void TryReserve_WhenNotEnoughStock_ReturnsFalseAndKeepsReserved()
    {
        var product = CreateProduct(total: 5);

        var result = product.TryReserve(10);

        Assert.False(result);
        Assert.Equal(0, product.ReservedQuantity); // reservation unchanged
        Assert.Equal(5, product.AvailableQuantity);
    }

    [Fact]
    public void TryReserve_CanReserveEntireStock()
    {
        var product = CreateProduct(total: 8);

        var result = product.TryReserve(8);

        Assert.True(result);
        Assert.Equal(0, product.AvailableQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void TryReserve_WithNonPositiveQuantity_Throws(int quantity)
    {
        var product = CreateProduct(total: 10);

        Assert.Throws<ArgumentException>(() => product.TryReserve(quantity));
    }

    // ---------- Release ----------

    [Fact]
    public void Release_ReturnsItemsFromReservation()
    {
        var product = CreateProduct(total: 10, reserved: 6);

        product.Release(4);

        Assert.Equal(2, product.ReservedQuantity);
        Assert.Equal(8, product.AvailableQuantity);
    }

    [Fact]
    public void Release_CannotReleaseMoreThanReserved()
    {
        var product = CreateProduct(total: 10, reserved: 3);

        Assert.Throws<InvalidOperationException>(() => product.Release(5));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void Release_WithNonPositiveQuantity_Throws(int quantity)
    {
        var product = CreateProduct(total: 10, reserved: 5);

        Assert.Throws<ArgumentException>(() => product.Release(quantity));
    }
}