# Site_Api_V2 Configuration & Secrets Setup

Committed `appsettings.json` intentionally leaves database credentials and JWT signing keys blank.

## Local Development (`dotnet user-secrets` / Visual Studio 2026 Manage User Secrets)

Run from `Site_Api_V2/Site_Api_V2/`:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=<SQL2012_HOST>;Database=<DB_NAME>;User Id=<USER>;Password=<PASSWORD>;Encrypt=False;TrustServerCertificate=True;"
dotnet user-secrets set "Jwt:Key" "<REPLACE_WITH_32_PLUS_CHAR_RANDOM_SECRET>"
```

Or right-click `Site_Api_V2` in Visual Studio 2026 Solution Explorer -> **Manage User Secrets**.

## Endpoints (Development)

- Health: `/health`
- OpenAPI JSON: `/openapi/v1.json`
- Scalar UI: `/scalar`
- Swagger UI: `/swagger`
