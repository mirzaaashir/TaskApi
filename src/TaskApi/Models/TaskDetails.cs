namespace TaskApi.Models;

/// <summary>
/// A complex type (not an entity — it has no key and no identity of its own).
/// EF Core 10 maps this directly into a single native <c>json</c> column on the
/// owning table via <c>ComplexProperty(...).ToJson()</c> in
/// <see cref="TaskApi.Data.AppDbContext.OnModelCreating"/>, instead of splitting
/// it across extra columns or a separate owned-entity table.
/// </summary>
public sealed class TaskDetails
{
    /// <summary>
    /// Required so the complex type satisfies EF Core's rule that an optional
    /// complex type must define at least one required property.
    /// </summary>
    public required TaskPriority Priority { get; set; }

    /// <summary>Free-form labels for the task, stored as a JSON array inside the column.</summary>
    public List<string> Tags { get; set; } = [];

    /// <summary>Optional free-text notes.</summary>
    public string? Notes { get; set; }
}
