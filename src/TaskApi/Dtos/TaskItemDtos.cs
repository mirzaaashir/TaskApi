using TaskApi.Models;

namespace TaskApi.Dtos;

/// <summary>Payload for creating a new task.</summary>
public sealed record CreateTaskRequest(
    string Title,
    TaskPriority Priority,
    List<string>? Tags,
    string? Notes);

/// <summary>Payload for updating an existing task.</summary>
public sealed record UpdateTaskRequest(
    string Title,
    bool IsCompleted,
    TaskPriority Priority,
    List<string>? Tags,
    string? Notes);

/// <summary>Small aggregate returned by the summary endpoint.</summary>
public sealed record TaskSummaryResponse(
    int TotalCount,
    int CompletedCount,
    int OutstandingCount);
