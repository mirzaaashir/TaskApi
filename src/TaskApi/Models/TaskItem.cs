namespace TaskApi.Models;

/// <summary>
/// The main entity of the API. Has a relational shape (Id, Title, IsCompleted,
/// CreatedAt) plus a <see cref="Details"/> complex type that EF Core 10 stores
/// in a single native JSON column rather than extra relational columns.
/// </summary>
public class TaskItem
{
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    /// C# 14 "field" keyword: lets us add validation logic to the setter of an
    /// auto-implemented property without hand-declaring a private backing field.
    /// The compiler synthesizes the backing field and "field" refers to it.
    /// </summary>
    public required string Title
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Title cannot be empty or whitespace.", nameof(value))
            : value.Trim();
    }

    public bool IsCompleted { get; set; }

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>The JSON-mapped complex type — see <see cref="TaskDetails"/>.</summary>
    public required TaskDetails Details { get; set; }
}
