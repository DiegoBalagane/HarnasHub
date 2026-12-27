using ErrorOr;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.ReadReceipts.GetReadReceipts;

/// <summary>Who of the squad has and has not confirmed reading one plan or tactic.</summary>
public record GetReadReceiptsQuery(ReadReceiptKind Kind, Guid TargetId) : IRequest<ErrorOr<ReadReceiptsDto>>;

/// <summary>Squad nicknames split by whether they confirmed; <paramref name="IsReadByMe"/> is the caller's own state.</summary>
public record ReadReceiptsDto(bool IsReadByMe, List<string> Read, List<string> Unread);
