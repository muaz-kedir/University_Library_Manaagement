# Security Foundation

## JWT Bearer Authentication (Preparation Only)
Full staff login/token issuance and staff account CRUD (`US-01`, `US-02`) are implemented in a later module phase. The foundation configures:
- Options class: `JwtOptions` (`Jwt:Issuer`, `Jwt:Audience`, `Jwt:SecretKey` ≥ 32 chars, `Jwt:ExpirationMinutes`).
- Strict `TokenValidationParameters`:
  - `ValidateIssuer = true`
  - `ValidateAudience = true`
  - `ValidateIssuerSigningKey = true`
  - `ValidateLifetime = true` (`ClockSkew = 1 minute`)
- `RequireHttpsMetadata = true` outside `Development`.
- No hardcoded signing key, no fake login endpoint, no default staff passwords.

## Authorization Policies
Defined in [AuthorizationPolicies.cs](file:///home/muazkedir/Desktop/University_Library_Manaagement/Library.Api/Extensions/AuthorizationPolicies.cs):
- **`StaffOnly`**: authenticated user with role `Manager` or `Assistant`.
- **`ManagerOnly`**: authenticated user with role `Manager` only (Assistants receive `HTTP 403`).

## Password Hashing
`IPasswordHasher` → `BCryptPasswordHasher` (`BCrypt.Net-Next`) hashes all staff passwords (`BR-31`). Plaintext passwords and hashes are never logged.

## CORS Protection
Named policy `UlmsFrontend` (`Cors:AllowedOrigins`). Explicit origins only — **never** `AllowAnyOrigin()` with credentials. When no origins are configured, cross-origin access is denied by default.

## Logging Hygiene
Never log passwords, password hashes, JWT secrets, authorization headers/tokens, SMTP passwords, or database passwords.
