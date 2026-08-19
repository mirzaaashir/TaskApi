namespace TaskApi.Models;

/// <summary>
/// Priority levels for a task. Stored as a string inside the JSON-mapped
/// <see cref="TaskDetails"/> complex type so the raw JSON column stays human-readable.
/// </summary>
public enum TaskPriority
{
    Low,
    Medium,
    High,
    Critical
}
