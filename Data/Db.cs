using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace demo1;

internal static class Db
{
    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("OBUV_DB_CONNECTION")
        ?? "Host=localhost;Port=5432;Database=ShoesMarket;Username=postgres;Password=12358";

    public record AuthResult(int UserId, string FullName, string RoleName);

    public static async Task<AuthResult?> AuthenticateUserAsync(string login, string password)
    {
        const string sql = @"
SELECT u.id,
       u.full_name,
       r.role_name
FROM public.users u
LEFT JOIN public.roles r ON r.id = u.role_id
WHERE u.login = @login
  AND u.password = @password
LIMIT 1;";

        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("login", login);
        cmd.Parameters.AddWithValue("password", password);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        var userId = reader.GetInt32(0);
        var fullName = reader.IsDBNull(1) ? "" : reader.GetString(1);
        var roleName = reader.IsDBNull(2) ? "" : reader.GetString(2);
        return new AuthResult(userId, fullName, roleName);
    }

    public static async Task<List<ProductDto>> GetProductsAsync(
        int? categoryId,
        int? manufacturerId,
        string? searchText,
        ProductSortKey sortKey,
        bool applyFiltersAndSort)
    {
        var where = new List<string>();
        if (applyFiltersAndSort)
        {
            if (categoryId.HasValue)
                where.Add("p.category_id = @categoryId");
            if (manufacturerId.HasValue)
                where.Add("p.manufacturer_id = @manufacturerId");
            if (!string.IsNullOrWhiteSpace(searchText))
                where.Add("(p.product_name ILIKE '%' || @search || '%' OR p.article ILIKE '%' || @search || '%')");
        }

        var whereSql = where.Count == 0 ? "" : "WHERE " + string.Join(" AND ", where);

        string orderBy = sortKey switch
        {
            ProductSortKey.PriceAsc => "p.price ASC",
            ProductSortKey.PriceDesc => "p.price DESC",
            ProductSortKey.NameAsc => "p.product_name ASC",
            ProductSortKey.StockDesc => "p.stock_quantity DESC",
            _ => "p.id ASC"
        };
        if (!applyFiltersAndSort)
            orderBy = "p.id ASC";

        string sql = $@"
SELECT p.id,
       p.article,
       p.product_name,
       p.unit_of_measure,
       p.price,
       p.stock_quantity,
       p.current_discount,
       c.id AS category_id,
       c.category_name,
       m.id AS manufacturer_id,
       m.manufacturer_name,
       s.id AS supplier_id,
       s.supplier_name,
       p.description,
       p.photo
FROM public.products p
LEFT JOIN public.product_categories c ON c.id = p.category_id
LEFT JOIN public.manufacturers m ON m.id = p.manufacturer_id
LEFT JOIN public.suppliers s ON s.id = p.supplier_id
{whereSql}
ORDER BY {orderBy};";

        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);

        if (applyFiltersAndSort)
        {
            if (categoryId.HasValue) cmd.Parameters.AddWithValue("categoryId", categoryId.Value);
            if (manufacturerId.HasValue) cmd.Parameters.AddWithValue("manufacturerId", manufacturerId.Value);
            if (!string.IsNullOrWhiteSpace(searchText)) cmd.Parameters.AddWithValue("search", searchText);
        }

        var result = new List<ProductDto>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(new ProductDto
            {
                Id = reader.GetInt32(0),
                Article = reader.GetString(1),
                ProductName = reader.GetString(2),
                UnitOfMeasure = reader.GetString(3),
                Price = reader.GetDecimal(4),
                StockQuantity = reader.GetInt32(5),
                CurrentDiscount = reader.GetInt32(6),
                CategoryId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                CategoryName = reader.IsDBNull(8) ? "" : reader.GetString(8),
                ManufacturerId = reader.IsDBNull(9) ? null : reader.GetInt32(9),
                ManufacturerName = reader.IsDBNull(10) ? "" : reader.GetString(10),
                SupplierId = reader.IsDBNull(11) ? null : reader.GetInt32(11),
                SupplierName = reader.IsDBNull(12) ? "" : reader.GetString(12),
                    Description = reader.IsDBNull(13) ? null : reader.GetString(13),
                    Photo = reader.IsDBNull(14) ? null : reader.GetString(14),
            });
        }

        return result;
    }

    public static async Task<List<IdName>> GetCategoriesAsync()
    {
        const string sql = "SELECT id, category_name FROM public.product_categories ORDER BY category_name;";
        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);

        var result = new List<IdName>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Add(new IdName(reader.GetInt32(0), reader.GetString(1)));
        return result;
    }

    public static async Task<List<IdName>> GetManufacturersAsync()
    {
        const string sql = "SELECT id, manufacturer_name FROM public.manufacturers ORDER BY manufacturer_name;";
        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);

        var result = new List<IdName>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Add(new IdName(reader.GetInt32(0), reader.GetString(1)));
        return result;
    }

    public static async Task<List<IdName>> GetSuppliersAsync()
    {
        const string sql = "SELECT id, supplier_name FROM public.suppliers ORDER BY supplier_name;";
        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);

        var result = new List<IdName>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Add(new IdName(reader.GetInt32(0), reader.GetString(1)));
        return result;
    }

    public static async Task<int> CreateProductAsync(ProductInput input)
    {
        const string sql = @"
INSERT INTO public.products
    (article, product_name, unit_of_measure, price, stock_quantity, current_discount,
     category_id, manufacturer_id, supplier_id, description, photo)
VALUES
    (@article, @product_name, @unit_of_measure, @price, @stock_quantity, @current_discount,
     @category_id, @manufacturer_id, @supplier_id, @description, @photo)
RETURNING id;";

        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue("article", input.Article);
        cmd.Parameters.AddWithValue("product_name", input.ProductName);
        cmd.Parameters.AddWithValue("unit_of_measure", input.UnitOfMeasure);
        cmd.Parameters.AddWithValue("price", input.Price);
        cmd.Parameters.AddWithValue("stock_quantity", input.StockQuantity);
        cmd.Parameters.AddWithValue("current_discount", input.CurrentDiscount);
        cmd.Parameters.AddWithValue("category_id", (object?)input.CategoryId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("manufacturer_id", (object?)input.ManufacturerId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("supplier_id", (object?)input.SupplierId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("description", (object?)input.Description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("photo", (object?)input.Photo ?? DBNull.Value);

        var idObj = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(idObj);
    }

    public static async Task UpdateProductAsync(int productId, ProductInput input)
    {
        const string sql = @"
UPDATE public.products
SET article = @article,
    product_name = @product_name,
    unit_of_measure = @unit_of_measure,
    price = @price,
    stock_quantity = @stock_quantity,
    current_discount = @current_discount,
    category_id = @category_id,
    manufacturer_id = @manufacturer_id,
    supplier_id = @supplier_id,
    description = @description,
    photo = @photo
WHERE id = @id;";

        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue("id", productId);
        cmd.Parameters.AddWithValue("article", input.Article);
        cmd.Parameters.AddWithValue("product_name", input.ProductName);
        cmd.Parameters.AddWithValue("unit_of_measure", input.UnitOfMeasure);
        cmd.Parameters.AddWithValue("price", input.Price);
        cmd.Parameters.AddWithValue("stock_quantity", input.StockQuantity);
        cmd.Parameters.AddWithValue("current_discount", input.CurrentDiscount);
        cmd.Parameters.AddWithValue("category_id", (object?)input.CategoryId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("manufacturer_id", (object?)input.ManufacturerId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("supplier_id", (object?)input.SupplierId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("description", (object?)input.Description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("photo", (object?)input.Photo ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task DeleteProductAsync(int productId)
    {
        const string sql = "DELETE FROM public.products WHERE id = @id;";
        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", productId);
        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task<ProductDto?> GetProductByIdAsync(int productId)
    {
        const string sql = @"
SELECT p.id,
       p.article,
       p.product_name,
       p.unit_of_measure,
       p.price,
       p.stock_quantity,
       p.current_discount,
       c.id AS category_id,
       c.category_name,
       m.id AS manufacturer_id,
       m.manufacturer_name,
       s.id AS supplier_id,
       s.supplier_name,
       p.description,
       p.photo
FROM public.products p
LEFT JOIN public.product_categories c ON c.id = p.category_id
LEFT JOIN public.manufacturers m ON m.id = p.manufacturer_id
LEFT JOIN public.suppliers s ON s.id = p.supplier_id
WHERE p.id = @id
LIMIT 1;";

        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", productId);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return new ProductDto
        {
            Id = reader.GetInt32(0),
            Article = reader.GetString(1),
            ProductName = reader.GetString(2),
            UnitOfMeasure = reader.GetString(3),
            Price = reader.GetDecimal(4),
            StockQuantity = reader.GetInt32(5),
            CurrentDiscount = reader.GetInt32(6),
            CategoryId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
            CategoryName = reader.IsDBNull(8) ? "" : reader.GetString(8),
            ManufacturerId = reader.IsDBNull(9) ? null : reader.GetInt32(9),
            ManufacturerName = reader.IsDBNull(10) ? "" : reader.GetString(10),
            SupplierId = reader.IsDBNull(11) ? null : reader.GetInt32(11),
            SupplierName = reader.IsDBNull(12) ? "" : reader.GetString(12),
            Description = reader.IsDBNull(13) ? null : reader.GetString(13),
            Photo = reader.IsDBNull(14) ? null : reader.GetString(14),
        };
    }

    public static async Task<List<OrderDto>> GetOrdersAsync()
    {
        const string sql = @"
SELECT o.id,
       o.order_number,
       o.order_date,
       o.delivery_date,
       o.pickup_point_id,
       pp.address,
       o.user_id,
       u.full_name,
       o.receipt_code,
       o.order_status
FROM public.orders o
LEFT JOIN public.pickup_points pp ON pp.id = o.pickup_point_id
LEFT JOIN public.users u ON u.id = o.user_id
ORDER BY o.order_date DESC, o.id DESC;";

        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);

        var result = new List<OrderDto>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(new OrderDto
            {
                Id = reader.GetInt32(0),
                OrderNumber = reader.GetInt32(1),
                OrderDate = reader.GetDateTime(2),
                DeliveryDate = reader.GetDateTime(3),
                PickupPointId = reader.IsDBNull(4) ? null : reader.GetInt32(4),
                PickupAddress = reader.IsDBNull(5) ? "" : reader.GetString(5),
                UserId = reader.IsDBNull(6) ? null : reader.GetInt32(6),
                UserFullName = reader.IsDBNull(7) ? "" : reader.GetString(7),
                ReceiptCode = reader.GetInt32(8),
                OrderStatus = reader.IsDBNull(9) ? "" : reader.GetString(9)
            });
        }

        return result;
    }

    public static async Task<List<OrderItemDto>> GetOrderItemsAsync(int orderId)
    {
        const string sql = @"
SELECT oi.id,
       oi.product_id,
       p.article,
       p.product_name,
       oi.quantity
FROM public.order_items oi
JOIN public.products p ON p.id = oi.product_id
WHERE oi.order_id = @orderId
ORDER BY oi.id;";

        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("orderId", orderId);

        var result = new List<OrderItemDto>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(new OrderItemDto
            {
                Id = reader.GetInt32(0),
                ProductId = reader.GetInt32(1),
                Article = reader.GetString(2),
                ProductName = reader.GetString(3),
                Quantity = reader.GetInt32(4),
            });
        }

        return result;
    }

    public static async Task<int> CreateOrderAsync(OrderInput order, IReadOnlyList<OrderItemInput> items)
    {
        const string insertOrderSql = @"
INSERT INTO public.orders
    (order_number, order_date, delivery_date, pickup_point_id, user_id, receipt_code, order_status)
VALUES
    (@order_number, @order_date, @delivery_date, @pickup_point_id, @user_id, @receipt_code, @order_status)
RETURNING id;";

        const string insertItemSql = @"
INSERT INTO public.order_items (order_id, product_id, quantity)
VALUES (@order_id, @product_id, @quantity);";

        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        int orderId;
        await using (var cmd = new NpgsqlCommand(insertOrderSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("order_number", order.OrderNumber);
            cmd.Parameters.AddWithValue("order_date", order.OrderDate);
            cmd.Parameters.AddWithValue("delivery_date", order.DeliveryDate);
            cmd.Parameters.AddWithValue("pickup_point_id", (object?)order.PickupPointId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("user_id", (object?)order.UserId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("receipt_code", order.ReceiptCode);
            cmd.Parameters.AddWithValue("order_status", order.OrderStatus);

            var idObj = await cmd.ExecuteScalarAsync();
            orderId = Convert.ToInt32(idObj);
        }

        foreach (var item in items)
        {
            await using var cmd = new NpgsqlCommand(insertItemSql, conn, tx);
            cmd.Parameters.AddWithValue("order_id", orderId);
            cmd.Parameters.AddWithValue("product_id", item.ProductId);
            cmd.Parameters.AddWithValue("quantity", item.Quantity);
            await cmd.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        return orderId;
    }

    public static async Task UpdateOrderAsync(int orderId, OrderInput order, IReadOnlyList<OrderItemInput> items)
    {
        const string updateOrderSql = @"
UPDATE public.orders
SET order_number = @order_number,
    order_date = @order_date,
    delivery_date = @delivery_date,
    pickup_point_id = @pickup_point_id,
    user_id = @user_id,
    receipt_code = @receipt_code,
    order_status = @order_status
WHERE id = @id;";

        const string deleteItemsSql = "DELETE FROM public.order_items WHERE order_id = @order_id;";

        const string insertItemSql = @"
INSERT INTO public.order_items (order_id, product_id, quantity)
VALUES (@order_id, @product_id, @quantity);";

        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await using (var cmd = new NpgsqlCommand(updateOrderSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("id", orderId);
            cmd.Parameters.AddWithValue("order_number", order.OrderNumber);
            cmd.Parameters.AddWithValue("order_date", order.OrderDate);
            cmd.Parameters.AddWithValue("delivery_date", order.DeliveryDate);
            cmd.Parameters.AddWithValue("pickup_point_id", (object?)order.PickupPointId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("user_id", (object?)order.UserId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("receipt_code", order.ReceiptCode);
            cmd.Parameters.AddWithValue("order_status", order.OrderStatus);
            await cmd.ExecuteNonQueryAsync();
        }

        await using (var cmd = new NpgsqlCommand(deleteItemsSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("order_id", orderId);
            await cmd.ExecuteNonQueryAsync();
        }

        foreach (var item in items)
        {
            await using var cmd = new NpgsqlCommand(insertItemSql, conn, tx);
            cmd.Parameters.AddWithValue("order_id", orderId);
            cmd.Parameters.AddWithValue("product_id", item.ProductId);
            cmd.Parameters.AddWithValue("quantity", item.Quantity);
            await cmd.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
    }

    public static async Task DeleteOrderAsync(int orderId)
    {
        const string sql = "DELETE FROM public.orders WHERE id = @id;";
        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", orderId);
        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task<OrderDto?> GetOrderByIdAsync(int orderId)
    {
        const string sql = @"
SELECT o.id,
       o.order_number,
       o.order_date,
       o.delivery_date,
       o.pickup_point_id,
       pp.address,
       o.user_id,
       u.full_name,
       o.receipt_code,
       o.order_status
FROM public.orders o
LEFT JOIN public.pickup_points pp ON pp.id = o.pickup_point_id
LEFT JOIN public.users u ON u.id = o.user_id
WHERE o.id = @id
LIMIT 1;";

        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", orderId);
        await using var reader = await cmd.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            return null;

        return new OrderDto
        {
            Id = reader.GetInt32(0),
            OrderNumber = reader.GetInt32(1),
            OrderDate = reader.GetDateTime(2),
            DeliveryDate = reader.GetDateTime(3),
            PickupPointId = reader.IsDBNull(4) ? null : reader.GetInt32(4),
            PickupAddress = reader.IsDBNull(5) ? "" : reader.GetString(5),
            UserId = reader.IsDBNull(6) ? null : reader.GetInt32(6),
            UserFullName = reader.IsDBNull(7) ? "" : reader.GetString(7),
            ReceiptCode = reader.GetInt32(8),
            OrderStatus = reader.IsDBNull(9) ? "" : reader.GetString(9)
        };
    }

    public static async Task<List<IdName>> GetUsersAsync()
    {
        const string sql = "SELECT id, full_name FROM public.users ORDER BY full_name;";
        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        var result = new List<IdName>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Add(new IdName(reader.GetInt32(0), reader.GetString(1)));
        return result;
    }

    public static async Task<List<PickupPointDto>> GetPickupPointsAsync()
    {
        const string sql = "SELECT id, address FROM public.pickup_points ORDER BY address;";
        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        var result = new List<PickupPointDto>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Add(new PickupPointDto(reader.GetInt32(0), reader.GetString(1)));
        return result;
    }

    public static async Task<List<ProductComboItem>> GetProductsForComboAsync()
    {
        const string sql = @"
SELECT id, article, product_name
FROM public.products
ORDER BY product_name, article;";
        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);

        var result = new List<ProductComboItem>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Add(new ProductComboItem(reader.GetInt32(0), reader.GetString(1), reader.GetString(2)));
        return result;
    }
}

