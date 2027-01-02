# BuildCore V3 Backend (`Site_Api_V2`) — .NET 10 + MS SQL Server 2012

![.NET](https://img.shields.io/badge/.NET-10.0%20LTS-512bd4?style=flat-square&logo=dotnet)
![EF Core](https://img.shields.io/badge/EF%20Core-10%20(Sql110)-512bd4?style=flat-square)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2012%20SSDT-cc2927?style=flat-square&logo=microsoftsqlserver)
![Tests](https://img.shields.io/badge/xUnit%20Integration-22%20Passing-16a34a?style=flat-square)

**BuildCore V3 Backend (`Site_Api_V2`)** is a clean, security-hardened **ASP.NET Core `.NET 10.0 (LTS)` Web API** paired with a **Visual Studio 2026 SSDT (`Sql110`) database project** for MS SQL Server 2012 and an xUnit `WebApplicationFactory` integration test suite.

> **V3 Upgrade:** This repository ([Construction_Site_BackEnd_V2](https://github.com/Sagar-BCS/Construction_Site_BackEnd_V2)) is the dedicated **V3 Backend** upgrading [Construction_Site_BackEnd](https://github.com/Sagar-BCS/Construction_Site_BackEnd) (V1 Backend), and powers **[Construction_Site_V3](https://github.com/Sagar-BCS/Construction_Site_V3)** (V3 Frontend).

---

## Project Lineage (`V1 → V2 → V3`)

| Version | Frontend | Backend & Database |
|---|---|---|
| **V1** | [Construction_Site_Frontend](https://github.com/Sagar-BCS/Construction_Site_Frontend) | [Construction_Site_BackEnd](https://github.com/Sagar-BCS/Construction_Site_BackEnd) *(ASP.NET Core 8 + SQL Server 2012)* |
| **V2** | [Construction_Site_Frontend_MatUI](https://github.com/Sagar-BCS/Construction_Site_Frontend_MatUI) | Paired with V1 Backend |
| **V3 (This Repo)** | [Construction_Site_V3](https://github.com/Sagar-BCS/Construction_Site_V3) | **[Construction_Site_BackEnd_V2](https://github.com/Sagar-BCS/Construction_Site_BackEnd_V2)** *(`Site_Api_V2`: .NET 10 LTS + VS 2026 SSDT `Sql110` + xUnit)* |

---

## Key Upgrades Over V1 (`Construction_Site_BackEnd`)

- **Feature-Grouped Layered Architecture:** Organized cleanly across `Controllers/`, `Application/` (`Common`, `DTOs`, `Interfaces`, `Services`), `Domain/` (`Entities`, `Enums`), and `Infrastructure/` (`Persistence`, `Auth`, `Storage`, `OpenApi`, `Errors`).
- **MS SQL Server 2012 SSDT (`Sql110`):** Version-controlled `.sql` tables and SQL 2012 `MERGE` post-deployment seeds built via Visual Studio 2026 SSDT (`Site_Api_V2.Database.sqlproj`) alongside EF Core 10 configured with `UseCompatibilityLevel(110)` and `IEntityTypeConfiguration<T>`.
- **Security & Auth Hardening:**
  - Removed V1's unauthenticated mobile login endpoint; enforces `Status == "Active"`, `401 ProblemDetails` on bad credentials, `403` on inactive accounts, and login rate limiting (`auth-login`).
  - Static `Rfc2898DeriveBytes.Pbkdf2` (100k iterations, SHA-256) + `CryptographicOperations.FixedTimeEquals` with transparent V1 hash rehash on login.
  - Self-service `POST /api/v2/auth/change-password`.
  - `LocalFileStorageService` stores uploads outside `wwwroot` with extension, MIME, magic-byte, size, and `Path.GetFullPath` traversal checks.
- **Cohesive Use-Case Controllers & OpenAPI:**
  - RFC 9457 `ProblemDetails` global error handling (`GlobalExceptionHandler`), **Scalar** (`/scalar`) + **Swagger UI** (`/swagger`) with Bearer OpenAPI transformer, and standardized `PagedResult<T>`.
  - Fixed V1 role bugs (exact CSV role matching on `GET /api/v2/dashboard/menu`, enforcing max `1` Supervisor and max `1` Manager per site while allowing multi-site Managers, and SQL-backed `WorkSchedulePresets`).

---

## Solution Structure

```text
Site_Api_V2/
├── Site_Api_V2.slnx                 # Visual Studio 2026 XML solution
├── Site_Api_V2/                     # ASP.NET Core .NET 10 Web API
│   ├── Controllers/                 # Health, Auth, Dashboard, Sites (+ upcoming modules)
│   ├── Application/                 # Common results/pagination, DTOs, Interfaces, Services
│   ├── Domain/                      # Entities & Enums
│   └── Infrastructure/              # EF Core AppDbContext/Configs, JWT, Storage, OpenAPI, Errors
├── Site_Api_V2.Database/            # Classic VS 2026 SSDT (.sqlproj, Sql110 / SQL Server 2012)
└── Site_Api_V2.Tests/               # xUnit + WebApplicationFactory integration tests
```

---

## Implemented Checkpoints

- `CP0.1` SSDT `Sql110` project & `.NET 10` Core Infrastructure (Scalar, Swagger, JWT, `ProblemDetails`, `LocalFileStorageService`)
- `CP0.2` Auth (`POST /login`, `POST /change-password`) & Dynamic Menu (`GET /api/v2/dashboard/menu`) (`14/14` tests)
- `CP1.1` Sites & User/Worker Assignments (`SitesController`, max 1 Supervisor & 1 Manager/site) (`17/17` tests)
- `CP1.4` Role-Adaptive Dashboard Summary, 3-Day Schedule & SQL-Backed `WorkSchedulePresets` (`22/22` tests)
- `CP2.1` Attendance & Calendar Heatmap (`AttendanceRecords`, clock-in/out, SARGable `my-report` + `heatmapDays`, single-query `admin/summary`, live `DashboardService` attendance; `26/26` tests)
- `CP2.4` Workforce (`Contractors`, `WorkerSubcategories`, `Workers` w/ accurate age & KYC docs, `Users` w/ unique IDs & authorized photo stream; `30/30` tests)
- `CP3.1` Machinery Catalog, Types (`DELETE /types/{id}` 409 guard), Billing Config (`Hourly`/`Daily`/`FixedMonthly`, `DeductDiesel`), outside-`wwwroot` Photo Stream & Hybrid SSDT Dummy Seed (`34/34` tests)
- `CP3.3` Machinery Logs (`Working`/`Idle`/`NoWork`/`Transfer`), Diesel Cost, Operator Autocomplete, Settlement Adjustments & Dev Seed (`38/38` tests)

---

## Getting Started

### Prerequisites
- **.NET SDK 10.0+** (or .NET 11 SDK targeting `net10.0`)
- **Visual Studio 2026** (with **SQL Server Data Tools / SSDT** workload for `.sqlproj`)
- **MS SQL Server 2012**

### Configure Secrets & Run
```powershell
cd Site_Api_V2
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=<SQL2012_HOST>;Database=<DB_NAME>;User Id=<USER>;Password=<PASSWORD>;Encrypt=False;TrustServerCertificate=True;"
dotnet user-secrets set "Jwt:Key" "<REPLACE_WITH_32_PLUS_CHAR_RANDOM_SECRET>"
cd ..
dotnet test Site_Api_V2.slnx
dotnet run --project Site_Api_V2/Site_Api_V2.csproj
```
