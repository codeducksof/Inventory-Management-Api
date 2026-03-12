#!/bin/bash
# Wait for SQL Server to be ready, then run schema script

echo "Waiting for SQL Server to start..."
sleep 15

until /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Inventory@1234" -Q "SELECT 1" -C &>/dev/null; do
  echo "SQL Server not ready yet, retrying in 5s..."
  sleep 5
done

echo "SQL Server is ready. Running schema..."

/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Inventory@1234" -C -Q "
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'InventoryDB')
BEGIN
    CREATE DATABASE InventoryDB;
END
"

/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Inventory@1234" -d InventoryDB -C -Q "
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Users' AND xtype='U')
BEGIN
    CREATE TABLE Users (
        Id           INT IDENTITY(1,1) PRIMARY KEY,
        Username     NVARCHAR(100)  NOT NULL UNIQUE,
        PasswordHash NVARCHAR(255)  NOT NULL,
        DisplayName  NVARCHAR(200)  NULL,
        IsActive     BIT            NOT NULL DEFAULT 1,
        CreatedAt    DATETIME2      NOT NULL DEFAULT GETUTCDATE()
    );
END

IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Products' AND xtype='U')
BEGIN
    CREATE TABLE Products (
        Id            INT IDENTITY(1,1) PRIMARY KEY,
        Code          NVARCHAR(50)   NOT NULL UNIQUE,
        Name          NVARCHAR(200)  NOT NULL,
        Description   NVARCHAR(500)  NULL,
        UnitPrice     DECIMAL(18,2)  NOT NULL DEFAULT 0,
        StockQuantity INT            NOT NULL DEFAULT 0,
        IsActive      BIT            NOT NULL DEFAULT 1,
        CreatedAt     DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt     DATETIME2      NULL
    );
END

IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='StockTransactions' AND xtype='U')
BEGIN
    CREATE TABLE StockTransactions (
        Id              INT IDENTITY(1,1) PRIMARY KEY,
        ProductId       INT            NOT NULL FOREIGN KEY REFERENCES Products(Id),
        TransactionType NVARCHAR(3)    NOT NULL CHECK (TransactionType IN ('IN', 'OUT')),
        Quantity        INT            NOT NULL CHECK (Quantity > 0),
        Reference       NVARCHAR(200)  NULL,
        CreatedBy       NVARCHAR(100)  NULL,
        CreatedAt       DATETIME2      NOT NULL DEFAULT GETUTCDATE()
    );
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Products_Code')
    CREATE INDEX IX_Products_Code        ON Products(Code);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Products_IsActive')
    CREATE INDEX IX_Products_IsActive    ON Products(IsActive);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Transactions_Product')
    CREATE INDEX IX_Transactions_Product ON StockTransactions(ProductId);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Transactions_Date')
    CREATE INDEX IX_Transactions_Date    ON StockTransactions(CreatedAt DESC);
"

echo "Schema ready."
