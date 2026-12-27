using ErrorOr;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.ReadReceipts.AcknowledgeRead;

/// <summary>The signed-in member confirms having read a plan (target = event) or a tactic.</summary>
public record AcknowledgeReadCommand(ReadReceiptKind Kind, Guid TargetId) : IRequest<ErrorOr<Success>>;
