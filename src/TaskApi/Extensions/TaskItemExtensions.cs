using TaskApi.Models;

namespace TaskApi.Extensions;

/// <summary>
/// C# 14 extension members: the new <c>extension(...)</c> block lets us declare
/// extension *properties* (not just methods) grouped under one receiver, which
/// was not possible before C# 14. Used by the "/api/tasks/summary" endpoint.
/// </summary>
public static class TaskItemExtensions
{
    extension(IEnumerable<TaskItem> tasks)
    {
        /// <summary>Extension property: number of completed tasks in the sequence.</summary>
        public int CompletedCount => tasks.Count(t => t.IsCompleted);

        /// <summary>Extension property: number of outstanding (not completed) tasks.</summary>
        public int OutstandingCount => tasks.Count(t => !t.IsCompleted);

        /// <summary>Extension method: filter tasks down to a given priority.</summary>
        public IEnumerable<TaskItem> WithPriority(TaskPriority priority) =>
            tasks.Where(t => t.Details.Priority == priority);
    }
}
