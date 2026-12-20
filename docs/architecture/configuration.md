# Configuration Management

Configuration is loaded in standard ASP.NET Core precedence:
1. `appsettings.json` (non-secret defaults)
2. `appsettings.{Environment}.json` (environment overrides)
3. `dotnet user-secrets` (local Development secrets)
4. Environment variables (Docker / CI / Production — double underscore `__` separator)

See [.env.example](file:///home/muazkedir/Desktop/University_Library_Manaagement/.env.example) for a complete safe template. **Never commit `.env`, real passwords, or JWT signing keys.**

## Configuration Sections

| Section | Key | Purpose |
|---|---|---|
| `Application` | `Name`, `TimeZone` | App metadata & `Africa/Addis_Ababa` local time |
| `ConnectionStrings` | `DefaultConnection` | PostgreSQL Npgsql connection string |
| `Database` | `SeedOnStartup` | Runs idempotent `DatabaseSeeder` on startup (`false` by default in prod) |
| `Jwt` | `Issuer`, `Audience`, `SecretKey`, `ExpirationMinutes` | JWT Bearer validation config |
| `Cors` | `AllowedOrigins[]` | Explicit React SPA origins (e.g., `http://localhost:5173` in dev) |
| `Swagger` | `Enabled` | Toggles Swagger UI (`true` in dev, `false` in prod) |
| `Serilog` | `MinimumLevel`, `WriteTo` | Structured console logging levels & template |
| `BootstrapManager` | `FullName`, `Username`, `Email`, `Password` | Optional first-run Manager bootstrap (remove password afterward) |
