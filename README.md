# Inventory Management API

A production-ready REST API for inventory management built with **C# ASP.NET Core**, applying **Repository Pattern** with JWT authentication, Dapper data access, and global error handling.

[![.NET Version](https://img.shields.io/badge/.NET-8.0-blue.svg)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

---

## What This Project Demonstrates

- **Layered Architecture** — แยก layer ชัดเจน (Controller → Service → Repository) แต่ละ layer ไม่ผูกติดกัน
- **JWT Authentication** — Login พร้อม token-based auth ทุก protected route
- **Repository Pattern** — Data access แยกออกจาก business logic สลับ ORM ได้โดยไม่กระทบ layer อื่น
- **DB Transaction** — Stock In/Out อัปเดตสต็อกและบันทึก movement ใน transaction เดียวเสมอ
- **Global Error Handling** — Middleware จัดการ exception ทุกประเภท ส่ง JSON response สม่ำเสมอ
- **Auto DB Seeding** — สร้าง admin user อัตโนมัติเมื่อ start ครั้งแรก

---

## Tech Stack

| Component | Technology |
|-----------|------------|
| Language | C# / .NET 8 |
| Web Framework | ASP.NET Core Web API |
| Database | SQL Server 2022 |
| Data Access | Dapper |
| Authentication | JWT (HS256) |
| Password Hashing | BCrypt |
| Documentation | Swagger / OpenAPI |
| Container | Docker + Docker Compose |

---

## Project Structure

```
App/
├── Controllers/                    # HTTP layer: parse request, call service, return response
│   ├── AuthController.cs
│   ├── HealthController.cs
│   ├── ProductsController.cs
│   └── StocksController.cs
├── Services/                       # Business logic: validation, rules
│   ├── IAuthService.cs / AuthService.cs
│   ├── IProductService.cs / ProductService.cs
│   ├── IStockService.cs / StockService.cs
│   └── JwtSettings.cs
├── Repositories/                   # Data access (Dapper): SQL queries เท่านั้น
│   ├── UserRepository.cs
│   ├── ProductRepository.cs
│   ├── StockRepository.cs          # Stock In/Out ใน DB transaction
│   └── StockTransactionRepository.cs
├── Models/                         # Domain entities
│   ├── Product.cs
│   ├── StockTransaction.cs
│   └── User.cs
├── DTOs/                           # Request / Response objects
│   ├── Auth/
│   ├── Products/
│   └── Stocks/
├── Data/                           # DB connection factory
│   ├── ISqlConnectionFactory.cs
│   └── SqlConnectionFactory.cs
├── Middleware/                     # Global exception handler
│   └── ExceptionHandlingMiddleware.cs
├── Helpers/
│   └── PasswordHelper.cs           # BCrypt wrapper
├── appsettings.json
└── Program.cs                      # DI registration, middleware pipeline
```

---

## Quick Start

### Option 1: Docker Compose (Recommended)

```bash
# Clone the repository
git clone <repository-url>
cd InventoryManagementApi

# Start all services (API + SQL Server)
docker-compose up --build

# Verify
curl http://localhost:8080/health
```

เปิด Swagger: **http://localhost:8080/swagger**

### Option 2: Local Development

```bash
# ต้องมี SQL Server (LocalDB หรือ SQL Server Express)
# รัน database.sql เพื่อสร้างตาราง

cd App
dotnet restore
dotnet run
```

---

## API Endpoints

### Health Check `(ไม่ต้องการ JWT)`

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/health` | สถานะ API |
| GET | `/health/detail` | สถานะพร้อม DB latency |
| GET | `/ready` | Kubernetes readiness probe |
| GET | `/live` | Kubernetes liveness probe |

### Authentication

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/auth/login` | เข้าสู่ระบบ รับ JWT token |

### Products `(ต้องการ JWT)`

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/products` | รายการสินค้าทั้งหมด |
| GET | `/api/products/{id}` | ดูสินค้าตาม ID |
| POST | `/api/products` | สร้างสินค้าใหม่ |
| PUT | `/api/products/{id}` | แก้ไขสินค้า |

### Stocks `(ต้องการ JWT)`

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/stocks/in` | เพิ่มสต็อก (Stock In) |
| POST | `/api/stocks/out` | ลดสต็อก (Stock Out) |
| GET | `/api/stocks/transactions` | ประวัติ movement ทั้งหมด |

---

## Usage Examples

### 1. Login

```bash
curl -X POST http://localhost:8080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username": "admin", "password": "Admin@123"}'
# {"token": "eyJhbGci...", "username": "admin", "expiresAt": "..."}

TOKEN="eyJhbGci..."
```

### 2. Create Product

```bash
curl -X POST http://localhost:8080/api/products \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"code": "PRD001", "name": "Laptop Dell XPS 15", "unitPrice": 45000}'
# {"id": 1, "code": "PRD001", "name": "Laptop Dell XPS 15", "stockQuantity": 0, ...}
```

### 3. Stock In

```bash
curl -X POST http://localhost:8080/api/stocks/in \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"productId": 1, "quantity": 50, "reference": "PO-2024-001"}'
```

### 4. Stock Out

```bash
curl -X POST http://localhost:8080/api/stocks/out \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"productId": 1, "quantity": 10, "reference": "SO-2024-001"}'
```

### 5. Transaction History

```bash
curl "http://localhost:8080/api/stocks/transactions?limit=20&offset=0" \
  -H "Authorization: Bearer $TOKEN"

# Filter by product
curl "http://localhost:8080/api/stocks/transactions?productId=1" \
  -H "Authorization: Bearer $TOKEN"
```

---

## Architecture

```
Client Request
     │
     ▼
┌─────────────────────────────────────────┐
│         ExceptionHandlingMiddleware      │  จับ exception ทุกประเภท → JSON
├─────────────────────────────────────────┤
│             Controller                   │  Parse request, call service
├─────────────────────────────────────────┤
│              Service                     │  Validation, business rules
├─────────────────────────────────────────┤
│            Repository                    │  SQL queries ด้วย Dapper
├─────────────────────────────────────────┤
│       SQL Server (via Dapper)            │  DB Transaction สำหรับ Stock In/Out
└─────────────────────────────────────────┘
```

---

## Database Schema

```
Users               — ผู้ใช้งานระบบ
Products            — ข้อมูลสินค้า (Code, Name, UnitPrice, StockQuantity)
StockTransactions   — ประวัติ movement (IN/OUT, Quantity, Reference, CreatedBy)
```

`StockTransactions.ProductId` → `Products.Id`

สคริปต์สร้างฐานข้อมูลอยู่ที่ `database.sql` (root ของโปรเจกต์)

---

## Configuration

| Variable | Description | Default |
|----------|-------------|---------|
| `ConnectionStrings__DefaultConnection` | SQL Server connection string | — |
| `Jwt__SecretKey` | JWT signing key (min 32 chars) | **Required** |
| `Jwt__Issuer` | JWT issuer | `InventoryManagementApi` |
| `Jwt__Audience` | JWT audience | `InventoryManagementApi` |
| `Jwt__ExpirationMinutes` | Token expiration (minutes) | `60` |

ตั้งค่าผ่าน `appsettings.json` หรือ environment variable (Docker)

---

## Error Response Format

```json
{
  "message": "Human-readable error message"
}
```

| HTTP Status | Description |
|-------------|-------------|
| `400` | Invalid input หรือ business rule violation |
| `401` | Missing หรือ invalid JWT token |
| `404` | Resource not found |
| `500` | Internal server error |

---

## Production Checklist

- [ ] เปลี่ยน `Jwt__SecretKey` ให้ยาวอย่างน้อย 32 ตัวอักษร
- [ ] เปลี่ยน `SA_PASSWORD` ใน docker-compose.yml
- [ ] ตั้งค่า `ASPNETCORE_ENVIRONMENT=Production`
- [ ] เปิดใช้ HTTPS
- [ ] จำกัด port 1433 ไม่ให้เปิดสู่ภายนอก
