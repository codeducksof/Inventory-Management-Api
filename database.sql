-- ============================================
-- Inventory Management API - Database Schema
-- ============================================

CREATE DATABASE InventoryDB;
GO

USE InventoryDB;
GO

-- Users Table
CREATE TABLE Users (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    Username     NVARCHAR(100)  NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255)  NOT NULL,
    DisplayName  NVARCHAR(200)  NULL,
    IsActive     BIT            NOT NULL DEFAULT 1,
    CreatedAt    DATETIME2      NOT NULL DEFAULT GETUTCDATE()
);

-- Products Table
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

-- Stock Transactions Table
CREATE TABLE StockTransactions (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    ProductId       INT            NOT NULL FOREIGN KEY REFERENCES Products(Id),
    TransactionType NVARCHAR(3)    NOT NULL CHECK (TransactionType IN ('IN', 'OUT')),
    Quantity        INT            NOT NULL CHECK (Quantity > 0),
    Reference       NVARCHAR(200)  NULL,
    CreatedBy       NVARCHAR(100)  NULL,
    CreatedAt       DATETIME2      NOT NULL DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_Products_Code       ON Products(Code);
CREATE INDEX IX_Products_IsActive   ON Products(IsActive);
CREATE INDEX IX_Transactions_Product ON StockTransactions(ProductId);
CREATE INDEX IX_Transactions_Date   ON StockTransactions(CreatedAt DESC);
GO

-- ============================================
-- NOTE: Admin user is auto-seeded on first startup
-- Username: admin  |  Password: Admin@123
-- (handled by AuthService.EnsureAdminUserAsync)
-- ============================================

