namespace HarnasHub.Application.Features.ProBenchmarks.Shared;

/// <summary>A role file that can't be used; the Polish message is shown as is.</summary>
public sealed class RoleFileException(string message) : Exception(message);
