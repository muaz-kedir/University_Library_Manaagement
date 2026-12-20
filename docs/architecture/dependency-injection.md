# Dependency Injection Strategy

All services are registered through three centralized extension methods called from [Program.cs](file:///home/muazkedir/Desktop/University_Library_Manaagement/Library.Api/Program.cs):

```csharp
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddPresentation(builder.Configuration, builder.Environment);
```

## Service Lifetimes

| Service | Lifetime | Layer | Reason |
|---|---|---|---|
| `IValidator<T>` (FluentValidation) | Scoped (default) | `Library.Application` | Auto-registered via `AddValidatorsFromAssembly` |
| `LibraryDbContext` | Scoped | `Library.Infrastructure` | One EF Core unit of work per HTTP request |
| `IClock` → `SystemClock` | Singleton | `Library.Infrastructure` | Stateless UTC / `Africa/Addis_Ababa` resolver |
| `IPasswordHasher` → `BCryptPasswordHasher` | Singleton | `Library.Infrastructure` | Stateless cryptographic hasher |
| `GlobalExceptionHandler` | Singleton | `Library.Api` | Stateless `IExceptionHandler` implementation |
| Future business services (`IMemberService`, etc.) | Scoped | `Library.Application` | Depend on scoped `LibraryDbContext` |
| Future SMTP / `IEmailSender` | Transient / Scoped | `Library.Infrastructure` | Lightweight outbound integration client |

## Health Checks Registration
`AddInfrastructure` registers `AddDbContextCheck<LibraryDbContext>("postgresql", tags: ["ready"])` whenever `ConnectionStrings:DefaultConnection` is configured.
