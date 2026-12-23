# ECOM-DotAng-W01 — Stationery E-Commerce Platform

Full-stack e-commerce platform for stationery products built with **ASP.NET Core 8 Web API**, **Entity Framework Core (SQL Server)**, **SignalR**, **QuestPDF**, and **Angular**.

## Architecture

```text
ECOM-DotAng-W01/
├── phase_1/
│   ├── phase_1.sln                  # .NET solution (API + xUnit tests)
│   ├── phase_1/                     # ASP.NET Core 8 Web API
│   │   ├── Controllers/             # REST endpoints (Auth, Orders, Products, Cart, Admin...)
│   │   ├── Services/                # Business logic (transactional checkout, MoMo, PDF invoice)
│   │   ├── Repositories/            # EF Core data access (AsNoTracking read queries)
│   │   ├── Data/                    # ApplicationDbContext & unique indexes
│   │   ├── DTOs/                    # Request & Response DTOs
│   │   ├── Hubs/                    # Authenticated SignalR NotificationHub
│   │   └── Middleware/              # RFC 9457 GlobalExceptionHandler (IExceptionHandler)
│   └── phase_1.Tests/               # xUnit + Moq unit test suite
└── fe_phase_1/                      # Angular Standalone Frontend
    └── src/app/
        ├── core/guards/             # Functional authGuard & adminGuard (CanActivateFn)
        ├── core/services/           # Real API services (AdminOrderService, etc.)
        └── features/                # Auth, Products, Checkout, User Profile, Admin
```

## Key Engineering Highlights

- **Transactional Checkout & Inventory Integrity**: `OrderService.CheckoutAsync` wraps checkout in a database transaction, validates vouchers and stock levels before deducting inventory, and rolls back atomically on failure.
- **Security & Access Control**:
  - No secrets in source control (configured via `dotnet user-secrets` / environment variables; see `phase_1/phase_1/appsettings.Example.json`).
  - IDOR protection on `GET /api/Orders/{id}` and `GET /api/Orders/{id}/invoice` (restricted to order owner or `Admin`).
  - Scoped SignalR notifications: low-stock alerts go strictly to `Clients.Group("Admins")` and order status updates go strictly to `Clients.User(userId)`.
  - Frontend route protection via functional `authGuard` (`/checkout`, `/profile`) and `adminGuard` (`/admin`).
- **Performance & Observability**: Unique database indexes (`Users.Email`, `Users.Username`, `Product.Slug`, `Category.Slug`, `Page.Slug`, `Voucher.Code`), `.AsNoTracking()` on read queries, `OrderResponseDto` mapping, `ILogger`, and `GlobalExceptionHandler`.

## Quick Start

### 1. Backend (`phase_1`)

Configure secrets locally with `dotnet user-secrets` (never commit real secrets to `appsettings.json`):

```bash
cd phase_1/phase_1
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=FresherDotNetDb;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "Jwt:Key" "YOUR_32_PLUS_CHARACTER_RANDOM_JWT_SECRET"
dotnet user-secrets set "EmailSettings:SenderEmail" "your-email@example.com"
dotnet user-secrets set "EmailSettings:SenderPassword" "YOUR_SMTP_APP_PASSWORD"
dotnet user-secrets set "Gemini:ApiKey" "YOUR_GEMINI_API_KEY"
```

Apply EF Core migrations and run the API:

```bash
dotnet ef database update --project phase_1/phase_1/phase_1.csproj
dotnet run --project phase_1/phase_1/phase_1.csproj
```

### 2. Run Backend Tests

```bash
dotnet test phase_1/phase_1.sln --configuration Release
```

### 3. Frontend (`fe_phase_1`)

```bash
cd fe_phase_1
npm ci
npx ng serve
```

Production build verification:

```bash
cd fe_phase_1
npx ng build --configuration production
```
