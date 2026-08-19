using Microsoft.EntityFrameworkCore;
using TaskApi.Data;
using TaskApi.Dtos;
using TaskApi.ErrorHandling;
using TaskApi.Extensions;
using TaskApi.Models;
using TaskApi.Serialization;

var builder = WebApplication.CreateBuilder(args);

// --- Services ------------------------------------------------------------

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString, sql =>
    {
        // SQL Server 2025 compatibility level so EF Core 10 uses the native
        // "json" column type (rather than nvarchar(max)) for JSON mappings.
        sql.UseCompatibilityLevel(170);
    }));

// .NET library feature: register the source-generated JSON context as the
// primary type resolver for minimal API request/response (de)serialization.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonSerializerContext.Default);
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();

// --- Middleware pipeline ---------------------------------------------------

// Global handler for anything that isn't caught closer to the source.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// --- Database setup (course/demo simplicity: creates the schema if missing) ----
// For a production app, prefer `dotnet ef migrations` + `db.Database.Migrate()`.
// See README.md for the equivalent migrations-based workflow.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}

// --- Endpoints ---------------------------------------------------------

var tasks = app.MapGroup("/api/tasks").WithTags("Tasks");

// GET /api/tasks — list all tasks.
tasks.MapGet("/", async (AppDbContext db) =>
    Results.Ok(await db.Tasks.AsNoTracking().OrderBy(t => t.CreatedAt).ToListAsync()))
    .WithName("GetTasks")
    .Produces<List<TaskItem>>();

// GET /api/tasks/summary — aggregate counts, built with C# 14 extension properties.
tasks.MapGet("/summary", async (AppDbContext db) =>
{
    var all = await db.Tasks.AsNoTracking().ToListAsync();
    var summary = new TaskSummaryResponse(all.Count, all.CompletedCount, all.OutstandingCount);
    return Results.Ok(summary);
})
    .WithName("GetTaskSummary")
    .Produces<TaskSummaryResponse>();

// GET /api/tasks/{id} — fetch a single task.
tasks.MapGet("/{id:guid}", async (Guid id, AppDbContext db) =>
    await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id) is { } task
        ? Results.Ok(task)
        : Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Task not found", detail: $"No task with id '{id}' exists."))
    .WithName("GetTaskById")
    .Produces<TaskItem>()
    .Produces(StatusCodes.Status404NotFound);

// POST /api/tasks — create a task.
tasks.MapPost("/", async (CreateTaskRequest request, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(request.Title))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [nameof(request.Title)] = ["Title is required."]
        });
    }

    TaskItem task;
    try
    {
        task = new TaskItem
        {
            Title = request.Title,
            Details = new TaskDetails
            {
                Priority = request.Priority,
                Tags = request.Tags ?? [],
                Notes = request.Notes
            }
        };
    }
    catch (ArgumentException ex)
    {
        // Thrown by the C# 14 `field`-backed Title setter on TaskItem.
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [nameof(request.Title)] = [ex.Message]
        });
    }

    db.Tasks.Add(task);
    await db.SaveChangesAsync();

    return Results.Created($"/api/tasks/{task.Id}", task);
})
    .WithName("CreateTask")
    .Produces<TaskItem>(StatusCodes.Status201Created)
    .ProducesValidationProblem();

// PUT /api/tasks/{id} — update an existing task.
tasks.MapPut("/{id:guid}", async (Guid id, UpdateTaskRequest request, AppDbContext db) =>
{
    var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id);
    if (task is null)
    {
        return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Task not found", detail: $"No task with id '{id}' exists.");
    }

    try
    {
        task.Title = request.Title;
    }
    catch (ArgumentException ex)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [nameof(request.Title)] = [ex.Message]
        });
    }

    task.IsCompleted = request.IsCompleted;
    task.Details.Priority = request.Priority;
    task.Details.Tags = request.Tags ?? [];
    task.Details.Notes = request.Notes;

    await db.SaveChangesAsync();
    return Results.Ok(task);
})
    .WithName("UpdateTask")
    .Produces<TaskItem>()
    .Produces(StatusCodes.Status404NotFound)
    .ProducesValidationProblem();

// DELETE /api/tasks/{id} — remove a task.
tasks.MapDelete("/{id:guid}", async (Guid id, AppDbContext db) =>
{
    var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id);
    if (task is null)
    {
        return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Task not found", detail: $"No task with id '{id}' exists.");
    }

    db.Tasks.Remove(task);
    await db.SaveChangesAsync();
    return Results.NoContent();
})
    .WithName("DeleteTask")
    .Produces(StatusCodes.Status204NoContent)
    .Produces(StatusCodes.Status404NotFound);

app.Run();

// Exposed for WebApplicationFactory-based integration tests.
public partial class Program;
