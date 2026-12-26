#region Usings

using HarnasHub.Api.Common;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.Nades.DeleteNadeVideo;
using HarnasHub.Application.Features.Nades.GetNadePoster;
using HarnasHub.Application.Features.Nades.GetNadeVideo;
using HarnasHub.Application.Features.Nades.GetNadeVideoUsage;
using HarnasHub.Application.Features.Nades.UploadNadeVideo;
using MediatR;
using Microsoft.AspNetCore.Http.Features;

#endregion

namespace HarnasHub.Api.Endpoints.Nades;

/// <summary>Own grenade videos under /api/nades.</summary>
public class NadeVideoEndpoints : IEndpoint
{
	#region Public Methods

	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/nades").WithTags("Nades").RequireAuthorization(AuthorizationPolicies.TeamMember);

		group.MapPost("/{nadeId:guid}/video", UploadAsync).RequireRateLimiting(RateLimitPolicies.NadeVideo);

		group.MapDelete("/{nadeId:guid}/video", async (Guid nadeId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DeleteNadeVideoCommand(nadeId), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});

		group.MapGet("/{nadeId:guid}/video", async (Guid nadeId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetNadeVideoQuery(nadeId), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		// Served through the API so the address stays the same and live updates do not make posters blink.
		group.MapGet("/{nadeId:guid}/video/poster", async (
			Guid nadeId, Guid v, HttpResponse response, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetNadePosterQuery(nadeId, v), cancellationToken);
			return result.Match(
				poster =>
				{
					// Overrides the no-store of /api: the address changes together with the video.
					response.Headers.CacheControl = "private, max-age=31536000, immutable";
					return Results.Stream(poster, "image/jpeg");
				},
				errors => errors.ToProblemResult());
		});

		group.MapGet("/video-usage", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetNadeVideoUsageQuery(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});
	}

	#endregion

	#region Private Methods

	private static async Task<IResult> UploadAsync(
		Guid nadeId, HttpRequest request, ISender sender, CancellationToken cancellationToken)
	{
		var sizeFeature = request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
		if (sizeFeature is { IsReadOnly: false })
		{
			sizeFeature.MaxRequestBodySize = UploadLimits.MaxNadeUploadRequestBytes;
		}

		if (!request.HasFormContentType)
		{
			return Rejected("Oczekiwano filmu i miniatury jako multipart/form-data.");
		}

		if (request.ContentLength > UploadLimits.MaxNadeUploadRequestBytes)
		{
			return Rejected("Film jest za duży.");
		}

		IFormCollection form;
		try
		{
			var options = new FormOptions { MultipartBodyLengthLimit = UploadLimits.MaxNadeUploadRequestBytes, ValueCountLimit = 4 };
			form = await request.ReadFormAsync(options, cancellationToken);
		}
		catch (Exception ex) when (ex is InvalidDataException or BadHttpRequestException)
		{
			return Rejected("Nie udało się odczytać przesłanych plików. Film może być za duży.");
		}

		var video = form.Files.GetFile("video");
		var poster = form.Files.GetFile("poster");
		if (video is null || poster is null || form.Files.Count != 2)
		{
			return Rejected("Wyślij dokładnie dwa pliki: film i miniaturę.");
		}

		// Checked before the bytes are copied into memory.
		if (video.Length > UploadLimits.MaxNadeVideoBytes || poster.Length > UploadLimits.MaxNadePosterBytes)
		{
			return Rejected("Film albo miniatura są za duże.");
		}

		var command = new UploadNadeVideoCommand(
			nadeId, await ReadAsync(video, cancellationToken), await ReadAsync(poster, cancellationToken));
		var result = await sender.Send(command, cancellationToken);
		return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
	}

	private static async Task<byte[]> ReadAsync(IFormFile file, CancellationToken cancellationToken)
	{
		using var buffer = new MemoryStream((int)file.Length);
		await file.CopyToAsync(buffer, cancellationToken);
		return buffer.ToArray();
	}

	private static IResult Rejected(string detail) =>
		Results.Problem(title: "Nades.InvalidVideo", detail: detail, statusCode: StatusCodes.Status400BadRequest);

	#endregion
}
