#region Usings

using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Benchmarks;

/// <summary>A demo that went into the values.</summary>
public record ProcessedDemo(string File, MapName Map, int Rounds, int PositionSamples, bool FromCache);

/// <summary>A file that didn't, and why.</summary>
public record SkippedDemo(string File, string Reason);

/// <summary>What happened to every file of the demo folder.</summary>
public record RunReport(IReadOnlyList<ProcessedDemo> Demos, IReadOnlyList<SkippedDemo> Skipped);

/// <summary>The reference values file; it holds no names or SteamIDs.</summary>
public record BenchmarkFile(
	DateTime CreatedAtUtc, int ParserVersion, int MinimumPlayers, int DemoCount, IReadOnlyList<BenchmarkRow> Values);
