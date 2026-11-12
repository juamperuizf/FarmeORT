using Domain.Battles;
using Domain.Enums;
using Domain.Matchmaking;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class RoundService(ITournamentRepository tournamentRepository, IEnrollmentRepository enrollmentRepository,
    IMatchmakingStrategy matchmakingStrategy, IRandomPlayerSelector randomPlayerSelector, IAuditTrail auditTrail)
    : IRoundService
{
    public (RoundGenerationResponse? Response, Notification Notification) GenerateRound(Guid actorId, Guid tournamentId)
    {
        var tournament = tournamentRepository.GetById(tournamentId);
        var notification = new Notification();
        if(tournament is null)
        {
            notification.AddError("No se encontró el torneo.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        if(tournament.Organizer.Id != actorId)
        {
            notification.AddError("Solo el organizador del torneo puede generar sus rondas.", NotificationErrorKind.Forbidden);
            return (null, notification);
        }

        var accepted = enrollmentRepository.GetAcceptedByTournamentId(tournamentId);
        var players = accepted.Select(enrollment => enrollment.Player).ToList();
        var (round, domainNotification) = tournament.GenerateRound(players, matchmakingStrategy, randomPlayerSelector);
        notification.Merge(domainNotification);
        if(notification.HasErrors)
        {
            return (null, notification);
        }

        if(round!.Number == 1)
        {
            auditTrail.Record(AuditedEntity.Tournament, tournament.Id, "First round generated. Tournament started.",
                actorId);
        }

        tournamentRepository.AddRound(round);
        var response = new RoundGenerationResponse(round!.Number, round.Battles.Select(battle =>
            new BattleCreatedResponse(battle.Id, battle.PlayerA.Nickname, battle.PlayerB.Nickname,
                battle.StartingPlayer.Nickname)).ToList());
        return (response, notification);
    }
}
