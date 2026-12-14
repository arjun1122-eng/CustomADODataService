/*
Run this script in SQL Server Management Studio (SSMS).
It creates the database, Products table, ProductAudit table, and sample rows.
*/
IF DB_ID(N'ADODataServiceDB') IS NULL
    CREATE DATABASE ADODataServiceDB;
GO

USE ADODataServiceDB;
GO

IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products
    (
        ProductId INT IDENTITY(1,1) PRIMARY KEY,
        ProductName NVARCHAR(100) NOT NULL,
        Category NVARCHAR(60) NOT NULL,
        Price DECIMAL(10,2) NOT NULL CHECK (Price > 0),
        Stock INT NOT NULL CHECK (Stock >= 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.ProductAudit', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProductAudit
    (
        AuditId INT IDENTITY(1,1) PRIMARY KEY,
        ProductId INT NOT NULL,
        [Action] NVARCHAR(50) NOT NULL,
        ActionDate DATETIME2 NOT NULL,
        CONSTRAINT FK_ProductAudit_Products
            FOREIGN KEY (ProductId) REFERENCES dbo.Products(ProductId)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Products)
BEGIN
    INSERT INTO dbo.Products (ProductName, Category, Price, Stock)
    VALUES
        (N'Laptop', N'Electronics', 55000.00, 10),
        (N'Keyboard', N'Accessories', 1200.00, 25),
        (N'Mouse', N'Accessories', 650.00, 40);
END;
GO
