#region Usings

using ErrorOr;
using HarnasHub.Application.Features.OpponentReport.Shared;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.FindOpponentPlayersOnFaceit;

/// <summary>Looks up the FACEIT accounts of the players seen in the opponent's demos.</summary>
public record FindOpponentPlayersOnFaceitCommand(string OpponentName) : IRequest<ErrorOr<OpponentFaceitLookupDto>>;
