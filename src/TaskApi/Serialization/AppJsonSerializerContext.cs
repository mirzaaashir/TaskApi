using System.Text.Json.Serialization;
using TaskApi.Dtos;
using TaskApi.Models;

namespace TaskApi.Serialization;

/// <summary>
/// .NET library feature: a System.Text.Json *source-generated* serializer
/// context. Instead of using reflection at run time to discover how to
/// (de)serialize each type, the JSON code for every type listed below is
/// emitted at compile time. This is registered as the first resolver in
/// Program.cs, which gives faster startup/throughput and makes the API
/// trimming- and Native AOT-friendly.
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(TaskItem))]
[JsonSerializable(typeof(List<TaskItem>))]
[JsonSerializable(typeof(TaskDetails))]
[JsonSerializable(typeof(CreateTaskRequest))]
[JsonSerializable(typeof(UpdateTaskRequest))]
[JsonSerializable(typeof(TaskSummaryResponse))]
public partial class AppJsonSerializerContext : JsonSerializerContext;
