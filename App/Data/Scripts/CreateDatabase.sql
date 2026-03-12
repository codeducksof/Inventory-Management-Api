-- Inventory Management API - Database Schema
-- Run this script on SQL Server to create the database and tables.

USE master;
GO

IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'InventoryDb')
BEGIN
    CREATE DATABASE InventoryDb;
END
GO

USE InventoryDb;
GO

-- Users table (for JWT login)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
BEGIN
    CREATE TABLE Users (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Username NVARCHAR(50) NOT NULL UNIQUE,
        PasswordHash NVARCHAR(256) NOT NULL,
        DisplayName NVARCHAR(100) NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
    );

    CREATE UNIQUE INDEX IX_Users_Username ON Users(Username);
END
GO

-- Products table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Products')
BEGIN
    CREATE TABLE Products (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Code NVARCHAR(50) NOT NULL UNIQUE,
        Name NVARCHAR(200) NOT NULL,
        Description NVARCHAR(500) NULL,
        UnitPrice DECIMAL(18,2) NOT NULL DEFAULT 0,
        StockQuantity INT NOT NULL DEFAULT 0,
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt DATETIME2 NULL
    );

    CREATE INDEX IX_Products_Code ON Products(Code);
    CREATE INDEX IX_Products_IsActive ON Products(IsActive);
END
GO

-- StockTransactions table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'StockTransactions')
BEGIN
    CREATE TABLE StockTransactions (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ProductId INT NOT NULL,
        TransactionType NVARCHAR(10) NOT NULL, -- 'IN' or 'OUT'
        Quantity INT NOT NULL,
        Reference NVARCHAR(200) NULL,
        CreatedBy NVARCHAR(50) NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        CONSTRAINT FK_StockTransactions_Product FOREIGN KEY (ProductId) REFERENCES Products(Id),
        CONSTRAINT CK_TransactionType CHECK (TransactionType IN ('IN', 'OUT')),
        CONSTRAINT CK_QuantityPositive CHECK (Quantity > 0)
    );

    CREATE INDEX IX_StockTransactions_ProductId ON StockTransactions(ProductId);
    CREATE INDEX IX_StockTransactions_CreatedAt ON StockTransactions(CreatedAt DESC);
END
GO
