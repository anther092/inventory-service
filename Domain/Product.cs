namespace WarehouseLeftoversWeb.Domain;

using System.ComponentModel.DataAnnotations.Schema;

public class Product
{
    public Guid Id { get; set; }
    public string Sku { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int TotalQuantity { get; set; }
    public int ReservedQuantity { get; set; }

    [NotMapped]
    public int AvailableQuantity => TotalQuantity - ReservedQuantity;
    
    // --- Бизнес-логика ---

    /// <summary>Зарезервировать quantity единиц. Возвращает false, если не хватает.</summary>
    public bool TryReserve(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentException("Количество должно быть положительным.", nameof(quantity));

        if (AvailableQuantity < quantity)
            return false;            

        ReservedQuantity += quantity;
        return true;
    }

    /// <summary>Вернуть из резерва quantity единиц (отмена заказа).</summary>
    public void Release(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentException("Количество должно быть положительным.", nameof(quantity));

        if (quantity > ReservedQuantity)
            throw new InvalidOperationException("Нельзя вернуть больше, чем зарезервировано.");

        ReservedQuantity -= quantity;
    }
}