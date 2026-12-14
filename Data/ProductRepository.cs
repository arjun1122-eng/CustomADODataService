using System.Data;
using CustomADODataService.Models;
using Microsoft.Data.SqlClient;

namespace CustomADODataService.Data;

public class ProductRepository : IProductRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public ProductRepository(IConfiguration configuration)
    {
        _connectionFactory = new SqlConnectionFactory(configuration);
    }

    // Disconnected model: SqlDataAdapter fills a DataSet; the connection is not
    // held open while the caller works with the returned rows.
    public async Task<List<Product>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        using var adapter = new SqlDataAdapter(
            "SELECT ProductId, ProductName, Category, Price, Stock FROM dbo.Products ORDER BY ProductId;",
            connection);

        var dataSet = new DataSet();
        adapter.Fill(dataSet, "Products");

        var products = new List<Product>();
        foreach (DataRow row in dataSet.Tables["Products"]!.Rows)
        {
            products.Add(MapProduct(row));
        }

        return products;
    }

    // Connected model: SqlConnection + SqlCommand with a parameterized query.
    public async Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT ProductId, ProductName, Category, Price, Stock
            FROM dbo.Products WHERE ProductId = @ProductId;
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;

        return new Product
        {
            ProductId = reader.GetInt32(0),
            ProductName = reader.GetString(1),
            Category = reader.GetString(2),
            Price = reader.GetDecimal(3),
            Stock = reader.GetInt32(4)
        };
    }

    public async Task<int> CreateAsync(Product product, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO dbo.Products (ProductName, Category, Price, Stock)
            OUTPUT INSERTED.ProductId
            VALUES (@ProductName, @Category, @Price, @Stock);
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        AddProductParameters(command, product);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task<bool> UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE dbo.Products
            SET ProductName = @ProductName, Category = @Category,
                Price = @Price, Stock = @Stock
            WHERE ProductId = @ProductId;
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        AddProductParameters(command, product);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = product.ProductId;
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM dbo.Products WHERE ProductId = @ProductId;";
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    // Transaction example: inserting a product and its audit record is one unit.
    // If either insert fails, both changes are rolled back.
    public async Task<int> CreateWithAuditAsync(
        Product product, string action, CancellationToken cancellationToken = default)
    {
        const string productSql = """
            INSERT INTO dbo.Products (ProductName, Category, Price, Stock)
            OUTPUT INSERTED.ProductId
            VALUES (@ProductName, @Category, @Price, @Stock);
            """;
        const string auditSql = """
            INSERT INTO dbo.ProductAudit (ProductId, Action, ActionDate)
            VALUES (@ProductId, @Action, SYSUTCDATETIME());
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            int productId;
            await using (var productCommand = new SqlCommand(productSql, connection, transaction))
            {
                AddProductParameters(productCommand, product);
                productId = Convert.ToInt32(await productCommand.ExecuteScalarAsync(cancellationToken));
            }

            await using (var auditCommand = new SqlCommand(auditSql, connection, transaction))
            {
                auditCommand.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
                auditCommand.Parameters.Add("@Action", SqlDbType.NVarChar, 50).Value = action;
                await auditCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return productId;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private static void AddProductParameters(SqlCommand command, Product product)
    {
        command.Parameters.Add("@ProductName", SqlDbType.NVarChar, 100).Value = product.ProductName;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 60).Value = product.Category;
        var price = command.Parameters.Add("@Price", SqlDbType.Decimal);
        price.Precision = 10;
        price.Scale = 2;
        price.Value = product.Price;
        command.Parameters.Add("@Stock", SqlDbType.Int).Value = product.Stock;
    }

    private static Product MapProduct(DataRow row) => new()
    {
        ProductId = Convert.ToInt32(row["ProductId"]),
        ProductName = Convert.ToString(row["ProductName"])!,
        Category = Convert.ToString(row["Category"])!,
        Price = Convert.ToDecimal(row["Price"]),
        Stock = Convert.ToInt32(row["Stock"])
    };
}
