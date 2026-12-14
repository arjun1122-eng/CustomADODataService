# CustomADODataService

ASP.NET Core Web API assignment demonstrating connected and disconnected ADO.NET, parameterized SQL, transactions, and in-memory caching.

## Requirements

- Visual Studio 2022/2026 with the **ASP.NET and web development** workload
- .NET 10 SDK
- SQL Server (LocalDB, Express, or a local SQL Server instance)
- SQL Server Management Studio (SSMS)

## 1. Create the database

1. Open SQL Server Management Studio.
2. Connect to your SQL Server instance.
3. Open `Database/SetupDatabase.sql`.
4. Execute the script.
5. It creates `ADODataServiceDB`, `Products`, `ProductAudit`, and three sample products.

## 2. Configure the connection string

Open `appsettings.json` and check `ConnectionStrings:DefaultConnection`.

Default:
`Server=localhost;Database=ADODataServiceDB;Trusted_Connection=True;TrustServerCertificate=True;`

If your SQL Server is a named Express instance, try:
`Server=.\SQLEXPRESS;Database=ADODataServiceDB;Trusted_Connection=True;TrustServerCertificate=True;`

Use the actual server/instance name shown in SSMS. Do not commit passwords or private credentials to GitHub.

## 3. Run the API

1. Open `CustomADODataService.csproj` in Visual Studio.
2. Allow NuGet packages to restore.
3. Build the solution.
4. Run the project (F5 or Ctrl+F5).
5. In Development mode, open the Swagger URL shown in the browser/output window.

Alternatively, from a terminal in the project folder:
```bash
dotnet restore
dotnet build
dotnet run
```

## API endpoints

| Method | URL | Purpose |
|---|---|---|
| GET | `/api/products` | Get all products (DataSet + SqlDataAdapter; cached) |
| GET | `/api/products/1` | Get one product |
| POST | `/api/products` | Create a product |
| POST | `/api/products/with-audit` | Create product and audit row in one transaction |
| PUT | `/api/products/1` | Update a product |
| DELETE | `/api/products/1` | Delete a product |

Example JSON body for POST/PUT:
```json
{
  "productName": "Headphones",
  "category": "Accessories",
  "price": 1800,
  "stock": 15
}
```

## How the assignment requirements are met

- **Repository / CRUD:** `Data/ProductRepository.cs` implements Create, Read, Update, and Delete using `SqlConnection` and `SqlCommand`.
- **Parameterized queries:** Every user-supplied SQL value is passed through typed SQL parameters.
- **Disconnected retrieval:** `GetAllAsync` uses `SqlDataAdapter` to fill a `DataSet`, then maps the table to product objects.
- **Transactions:** `CreateWithAuditAsync` inserts into `Products` and `ProductAudit` inside one SQL transaction. It commits on success and rolls back on failure.
- **Web API:** `Controllers/ProductsController.cs` exposes REST endpoints returning JSON / standard HTTP status codes.
- **Caching:** `Services/ProductService.cs` caches the all-products response using `IMemoryCache`. The expiration is configurable using `Cache:ExpirationMinutes` in `appsettings.json`. Create, update, and delete invalidate the cache.

## Suggested screenshots for submission

1. Project structure in Solution Explorer.
2. SQL Server database showing `Products` and `ProductAudit`.
3. Swagger page showing the API endpoints.
4. GET `/api/products` response with sample products.
5. POST `/api/products/with-audit` response and the corresponding audit row.
6. Successful build output.

## Notes

- The repository uses `Microsoft.Data.SqlClient`, the current SQL Server client package for .NET.
- This project intentionally does not include database passwords or machine-specific secrets.
- The sample connection string assumes Windows Integrated Authentication and a local SQL Server instance.
