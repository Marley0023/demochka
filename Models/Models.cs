using System;

namespace demo1;

public enum AppRole
{
    Guest,
    Client,
    Manager,
    Admin
}

internal enum ProductSortKey
{
    Default,
    PriceAsc,
    PriceDesc,
    NameAsc,
    StockDesc
}

internal sealed class IdName
{
    public IdName(int id, string name)
    {
        Id = id;
        Name = name;
    }

    public int Id { get; }
    public string Name { get; }

    public override string ToString() => Name;
}

internal sealed class PickupPointDto
{
    public PickupPointDto(int id, string address)
    {
        Id = id;
        Address = address;
    }

    public int Id { get; }
    public string Address { get; }

    public override string ToString() => Address;
}

internal sealed class ProductComboItem
{
    public ProductComboItem(int id, string article, string productName)
    {
        Id = id;
        Article = article;
        ProductName = productName;
    }

    public int Id { get; }
    public string Article { get; }
    public string ProductName { get; }

    public override string ToString() => $"{ProductName} ({Article})";
}

public sealed class ProductDto
{
    public int Id { get; set; }
    public string Article { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitOfMeasure { get; set; } = "";
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public int CurrentDiscount { get; set; }
    public int? CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public int? ManufacturerId { get; set; }
    public string ManufacturerName { get; set; } = "";
    public int? SupplierId { get; set; }
    public string SupplierName { get; set; } = "";
    public string? Description { get; set; }
    public string? Photo { get; set; }
}

internal sealed class ProductInput
{
    public required string Article { get; set; }
    public required string ProductName { get; set; }
    public required string UnitOfMeasure { get; set; }
    public required decimal Price { get; set; }
    public required int StockQuantity { get; set; }
    public int CurrentDiscount { get; set; } = 0;
    public int? CategoryId { get; set; }
    public int? ManufacturerId { get; set; }
    public int? SupplierId { get; set; }
    public string? Description { get; set; }
    public string? Photo { get; set; }
}

public sealed class OrderDto
{
    public int Id { get; set; }
    public int OrderNumber { get; set; }
    public DateTime OrderDate { get; set; }
    public DateTime DeliveryDate { get; set; }
    public int? PickupPointId { get; set; }
    public string PickupAddress { get; set; } = "";
    public int? UserId { get; set; }
    public string UserFullName { get; set; } = "";
    public int ReceiptCode { get; set; }
    public string OrderStatus { get; set; } = "";
}

public sealed class OrderItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string Article { get; set; } = "";
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
}

internal sealed class OrderItemInput
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}

internal sealed class OrderInput
{
    public int OrderNumber { get; set; }
    public DateTime OrderDate { get; set; }
    public DateTime DeliveryDate { get; set; }
    public int? PickupPointId { get; set; }
    public int? UserId { get; set; }
    public int ReceiptCode { get; set; }
    public string OrderStatus { get; set; } = "";
}

