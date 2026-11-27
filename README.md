# Janma Sewa

Janma Sewa is an educational college project that demonstrates the foundation of an online birth registration and certificate management portal for a Nepal municipality or ward.

> **Demo only:** This project is not an actual government service, is not affiliated with any government body, and does not accept applications or issue official certificates. Do not enter real personal information.

## Technology

- C# and ASP.NET Core MVC on .NET 10
- Razor views and Bootstrap 5 (included locally in `wwwroot/lib`)
- Entity Framework Core 10 with SQLite

## Project structure

- `Controllers` - MVC request handlers; currently includes the home page.
- `Models` - Application data models; currently includes the MVC error model.
- `Data` - EF Core database context.
- `Views` - Razor pages and shared layout.
- `ViewModels` - Reserved for page-specific view data as features are added.
- `wwwroot/css`, `wwwroot/js`, `wwwroot/images` - Static assets.

The application intentionally does not yet include registration, authentication, birth application forms, or administration features.

## Run locally

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then open a terminal in the project directory and run:

```powershell
dotnet restore
dotnet build
dotnet run
```

Open the local URL printed by `dotnet run` (typically `https://localhost:7xxx` or `http://localhost:5xxx`).

## SQLite and Entity Framework Core

`Program.cs` registers `ApplicationDbContext` with EF Core's SQLite provider. The connection string is configured in `appsettings.json` as `Data Source=janmasewa.db`; the database file is relative to the application's working directory.

The initial context has no entity sets, so this foundation does not create a database schema or database file on startup. When data models are added, install the EF Core design-time tools and create/apply a migration:

```powershell
dotnet add package Microsoft.EntityFrameworkCore.Design --version 10.0.0
dotnet tool install --global dotnet-ef --version 10.0.0
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## Local configuration and Git hygiene

`appsettings.json` contains only non-sensitive defaults and is safe to commit. Use `appsettings.Example.json` as a reference when creating local configuration; do not put credentials or private connection details in committed settings files. The repository ignores development/local settings, User Secrets files, environment files, private keys/certificates, database files, logs, build outputs, private uploads, and generated certificate documents. EF Core migration source files are not ignored and should be committed.

For development-only secrets, initialize .NET User Secrets once:

```powershell
dotnet user-secrets init
dotnet user-secrets set "SomeService:ApiKey" "your-local-value"
```

Replace the example key with a setting your local development code actually needs. User Secrets are stored outside the project directory and are loaded automatically in the Development environment after initialization. For deployment, provide secrets through environment variables (for example, `ConnectionStrings__DefaultConnection`) or a managed secret store, never through committed files.

SQLite databases, uploads, and generated certificates are local/runtime data, not source. Keep private documents and generated files outside `wwwroot` so static-file hosting cannot serve them. Never use real citizen information in demonstrations.
