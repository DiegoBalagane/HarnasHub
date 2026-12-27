using HarnasHub.Core.Enums;

namespace HarnasHub.Core.Entities;

/// <summary>A member's "I have read it" for a game plan (target = event) or a tactic; removed when the content changes.</summary>
public class ReadReceipt
{
	public Guid Id { get; set; }
	public ReadReceiptKind Kind { get; set; }
	public Guid TargetId { get; set; }
	public Guid UserId { get; set; }
	public DateTime ReadAtUtc { get; set; }
}
