# TaskApi

A small ASP.NET Core **Minimal API** for managing a task list, built as the final
assessment for the *AI-Powered .NET 10 / EF Core 10 / C# 14 / VS 2026 Insiders*
course. It exists to demonstrate — in a small, readable codebase — how to combine
Minimal APIs, EF Core 10's native JSON column mapping, a C# 14 language feature,
a .NET 10 library feature, and global error handling in one working project.

## Purpose

`TaskApi` exposes a CRUD API for **tasks**. Each task has ordinary relational
columns (`Id`, `Title`, `IsCompleted`, `CreatedAt`) plus a `Details` object
(priority, tags, notes) that EF Core 10 stores as a single native `json` column
instead of spreading it across extra tables/columns.

## Requirements

- **.NET 10 SDK** (tested with SDK `10.0.100`). Verify with:
  ```bash
  dotnet --version
  ```
- SQL Server 2025 (or Azure SQL) reachable from your machine. The easiest local
  option is the official Docker image — see [Database setup](#database-setup)
  below.
- Optionally, Visual Studio 2026 Insiders (any editor works — the project is a
  plain SDK-style `.csproj`, no VS-specific files are required).

## Restore & build

From the repository root:

```bash
dotnet restore
dotnet build
```

Both commands should complete with no errors using only the .NET 10 SDK — no
extra global tools are required to **build** the project.

## Database setup

The API talks to SQL Server 2025 so it can use EF Core 10's native `json`
column type. The easiest way to get one running locally is Docker:

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrong!Passw0rd" \
  -p 1433:1433 --name sql2025 -d mcr.microsoft.com/mssql/server:2025-latest
```

The connection string in `src/TaskApi/appsettings.json` already matches these
credentials:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost,1433;Database=TaskApiDb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True"
}
```

If you point at a different server, edit that value (or override it with
`dotnet user-secrets` / an environment variable
`ConnectionStrings__DefaultConnection`) before running the app.

**No manual migration step is required.** On startup the app calls
`Database.EnsureCreatedAsync()`, which creates the `TaskApiDb` database and the
`Tasks` table (including the JSON column) automatically if they don't exist
yet — so `dotnet run` alone is enough on a clean database server.

If you'd rather use EF Core migrations (recommended for anything beyond this
demo), swap `EnsureCreatedAsync()` in `Program.cs` for `MigrateAsync()` and run:

```bash
dotnet tool install --global dotnet-ef
cd src/TaskApi
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## Running the API

```bash
cd src/TaskApi
dotnet run
```

The console output shows the listening URL (`http://localhost:5080` by
default, see `Properties/launchSettings.json`). In the `Development`
environment, an OpenAPI document is available at `/openapi/v1.json`.

Sample requests are in `src/TaskApi/TaskApi.http` (works with the built-in
HTTP client in VS Code / Visual Studio / Rider), or use `curl`:

```bash
curl -X POST http://localhost:5080/api/tasks \
  -H "Content-Type: application/json" \
  -d '{"title":"Write README","priority":"High","tags":["course"],"notes":"Almost done"}'

curl http://localhost:5080/api/tasks
```

## Endpoints

| Method | Route                | Description                              |
|--------|-----------------------|------------------------------------------|
| GET    | `/api/tasks`          | List all tasks                           |
| GET    | `/api/tasks/summary`  | Total / completed / outstanding counts   |
| GET    | `/api/tasks/{id}`     | Get one task, 404 if not found            |
| POST   | `/api/tasks`          | Create a task, 400 on invalid input       |
| PUT    | `/api/tasks/{id}`     | Update a task, 400/404 as appropriate     |
| DELETE | `/api/tasks/{id}`     | Delete a task, 404 if not found           |

## Project layout

```
src/TaskApi/
  Program.cs                       Minimal API endpoint definitions & app wiring
  Data/AppDbContext.cs             EF Core 10 DbContext + JSON column mapping
  Models/TaskItem.cs               Entity (uses the C# 14 `field` keyword)
  Models/TaskDetails.cs            Complex type mapped to a JSON column
  Models/TaskPriority.cs           Enum stored as a string inside the JSON
  Dtos/TaskItemDtos.cs             Request/response records
  Extensions/TaskItemExtensions.cs C# 14 extension members
  Serialization/AppJsonSerializerContext.cs   System.Text.Json source generator
  ErrorHandling/GlobalExceptionHandler.cs     Global unhandled-exception handler
```

## Language & library features used

### C# 14 feature: the `field` keyword

`Models/TaskItem.cs` gives the `Title` auto-property a validating setter
without declaring a private backing field by hand:

```csharp
public required string Title
{
    get;
    set => field = string.IsNullOrWhiteSpace(value)
        ? throw new ArgumentException("Title cannot be empty or whitespace.", nameof(value))
        : value.Trim();
}
```

The compiler synthesizes the backing field; `field` refers to it directly
inside the accessor. This is new in C# 14 (previously you had to declare
`private string _title;` yourself).

As a bonus second feature, `Extensions/TaskItemExtensions.cs` uses the new C#
14 **extension members** syntax (`extension(IEnumerable<TaskItem> tasks) { ... }`)
to add extension *properties* (`CompletedCount`, `OutstandingCount`) alongside
an extension method, grouped in a single block — something the old
`this`-parameter extension method syntax couldn't express for properties.

### .NET 10 library feature: `System.Text.Json` source-generated serialization

`Serialization/AppJsonSerializerContext.cs` declares a
`JsonSerializerContext` decorated with `[JsonSerializable]` for every type the
API (de)serializes. It's registered as the first resolver in the minimal API
JSON options in `Program.cs`:

```csharp
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonSerializerContext.Default);
});
```

This replaces reflection-based (de)serialization with code generated at
compile time for faster startup/throughput and Native AOT / trimming
compatibility.

### EF Core 10: JSON column mapping for a complex type

`Data/AppDbContext.cs` maps `TaskItem.Details` (a `TaskDetails` **complex
type**, not a separate entity) into one native SQL Server `json` column:

```csharp
entity.ComplexProperty(t => t.Details, details =>
{
    details.ToJson();
    details.Property(d => d.Priority).HasConversion<string>();
});
```

Combined with `UseCompatibilityLevel(170)` on the SQL Server options (SQL
Server 2025), EF Core 10 uses the native `json` column type rather than
`nvarchar(max)`.

## Error handling

- **Invalid input** (empty title, missing required fields) returns
  `400 Bad Request` with an RFC 9457 `ValidationProblem` body describing which
  field failed.
- **Missing resources** (`GET`/`PUT`/`DELETE` on an unknown id) return
  `404 Not Found` with a `ProblemDetails` body.
- **Unhandled exceptions** are caught globally by
  `ErrorHandling/GlobalExceptionHandler.cs` (registered via
  `AddExceptionHandler`/`UseExceptionHandler`), logged through `ILogger`, and
  turned into a `500` `ProblemDetails` response instead of leaking a stack
  trace to the client.

## Notes

- No local NuGet package files are committed — every dependency is declared in
  `src/TaskApi/TaskApi.csproj` and restored via `dotnet restore`.
- `bin/`, `obj/`, and other user/IDE-specific files are excluded via
  `.gitignore`.
