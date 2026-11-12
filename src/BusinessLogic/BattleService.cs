using Domain.Elo;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class BattleService(IBattleRepository battleRepository, ISkillRepository skillRepository,
    IPlayerSkillRepository playerSkillRepository, IEnrollmentRepository enrollmentRepository,
    ITournamentRepository tournamentRepository, IEloRuleRepository eloRuleRepository,
    IEloCalculator eloCalculator) : IBattleService
{
    public (ResolveBattleResponse? Response, Notification Notification) ResolveBattle(Guid actorId, Guid battleId,
        ResolveBattleRequest request)
    {
        var notification = new Notification();
        var battle = battleRepository.GetById(battleId);
        if(battle is null)
        {
            notification.AddError("No se encontró la batalla.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        if(battle.Round.Tournament.Organizer.Id != actorId)
        {
            notification.AddError("Solo el organizador del torneo puede resolver esta batalla.",
                NotificationErrorKind.Forbidden);
            return (null, notification);
        }

        notification.Merge(battle.ValidateResolution(request.WinnerPlayerId, request.Comment));
        if(notification.HasErrors)
        {
            return (null, notification);
        }

        var winner = request.WinnerPlayerId == battle.PlayerA.Id ? battle.PlayerA : battle.PlayerB;
        var loser = winner.Id == battle.PlayerA.Id ? battle.PlayerB : battle.PlayerA;
        var loserEnrollment = enrollmentRepository.GetAcceptedByTournamentId(battle.Round.Tournament.Id)
            .SingleOrDefault(enrollment => enrollment.Player.Id == loser.Id);
        if(loserEnrollment is null)
        {
            notification.AddError("El jugador perdedor no tiene una inscripción aceptada en este torneo.",
                NotificationErrorKind.Conflict);
            return (null, notification);
        }

        var eloRule = eloRuleRepository.GetById(battle.Round.Tournament.EloRuleId);
        if(eloRule is null)
        {
            notification.AddError("No se encontró la regla de ELO del torneo.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        var playerAOldElo = battle.PlayerA.Elo;
        var playerBOldElo = battle.PlayerB.Elo;
        var (winnerElo, loserElo) = eloCalculator.Calculate(winner, loser, eloRule.KFactor);
        var playerANewElo = winner.Id == battle.PlayerA.Id ? winnerElo : loserElo;
        var playerBNewElo = winner.Id == battle.PlayerB.Id ? winnerElo : loserElo;
        var playerAChange = playerANewElo - playerAOldElo;
        var playerBChange = playerBNewElo - playerBOldElo;
        notification.Merge(battle.Resolve(request.WinnerPlayerId, request.Comment, playerAChange, playerBChange));
        notification.Merge(winner.UpdateElo(winnerElo));
        notification.Merge(loser.UpdateElo(loserElo));
        notification.Merge(loserEnrollment.Eliminate());
        if(notification.HasErrors)
        {
            return (null, notification);
        }

        battleRepository.SaveResolution();
        return (new ResolveBattleResponse(battle.Status.ToString(), winner.Nickname,
            battle.EloChangePlayerA!.Value, battle.EloChangePlayerB!.Value,
            battle.PlayerA.Elo, battle.PlayerB.Elo), notification);
    }

    public (IReadOnlyList<BattleResponse>? Battles, Notification Notification) GetBattles(Guid actorId,
        Role actorRole, GetBattlesQuery query)
    {
        var notification = new Notification();
        if(query.TournamentId is null || query.TournamentId == Guid.Empty)
        {
            notification.AddError("El id del torneo es obligatorio.");
            return (null, notification);
        }

        var (status, filterNotification) = ValidateFilters(query);
        if(filterNotification.HasErrors)
        {
            return (null, filterNotification);
        }

        var tournament = tournamentRepository.GetById(query.TournamentId.Value);
        if(tournament is null)
        {
            notification.AddError("No se encontró el torneo.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        if(!CanConsultBattles(actorId, actorRole, tournament))
        {
            return (null, CannotConsultBattles());
        }

        var battles = battleRepository.GetAll(new BattleFilter(tournament.Id, status, query.Round, query.PlayerId));
        return (battles.Select(ToResponse).ToList(), notification);
    }

    public IReadOnlyList<MyBattleResponse> GetMyBattles(Guid playerId, bool myTurn)
    {
        return battleRepository.GetByParticipant(playerId, myTurn)
            .Select(battle =>
            {
                var opponent = battle.PlayerA.Id == playerId ? battle.PlayerB : battle.PlayerA;
                var tournament = battle.Round.Tournament;
                var isMyTurn = battle.Status == BattleStatus.Pending && battle.CurrentPlayer?.Id == playerId
                    && !tournament.IsSuspended;
                return new MyBattleResponse(battle.Id, tournament.Name, battle.Round.Number,
                    opponent.Nickname, battle.Status.ToString(), isMyTurn, tournament.Status.ToString());
            }).ToList();
    }

    public (BattleDetailResponse? Battle, Notification Notification) GetBattle(Guid actorId, Role actorRole,
        Guid battleId)
    {
        var notification = new Notification();
        var battle = battleRepository.GetById(battleId);
        if(battle is null)
        {
            notification.AddError("No se encontró la batalla.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        if(!CanConsultBattles(actorId, actorRole, battle.Round.Tournament))
        {
            return (null, CannotConsultBattles());
        }

        return (ToDetailResponse(battle), notification);
    }

    public (LaunchSkillResponse? Response, Notification Notification) LaunchSkill(Guid actorId, Guid battleId,
        LaunchSkillRequest request)
    {
        var notification = new Notification();
        var battle = battleRepository.GetById(battleId);
        if(battle is null)
        {
            notification.AddError("No se encontró la batalla.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        if(request.SkillId == Guid.Empty)
        {
            notification.AddError("El id de la skill no puede estar vacío.");
            return (null, notification);
        }

        var skill = skillRepository.GetById(request.SkillId);
        if(skill is null)
        {
            notification.AddError("No se encontró la skill.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        var declaration = playerSkillRepository.GetByPlayerAndSkill(actorId, skill.Id);
        var (launch, domainNotification) = battle.LaunchSkill(actorId, skill, declaration, DateTime.UtcNow);
        notification.Merge(domainNotification);
        if(notification.HasErrors)
        {
            return (null, notification);
        }

        battleRepository.AddLaunch(launch!);
        return (new LaunchSkillResponse(launch!.Id, launch.TurnNumber, battle.Status.ToString(),
            battle.CurrentPlayer?.Nickname), notification);
    }

    private static (BattleStatus? Status, Notification Notification) ValidateFilters(GetBattlesQuery query)
    {
        var notification = new Notification();
        BattleStatus? status = null;
        if(query.Status is not null)
        {
            if(Enum.TryParse<BattleStatus>(query.Status, true, out var parsed) && Enum.IsDefined(parsed))
            {
                status = parsed;
            }
            else
            {
                notification.AddError("El estado de la batalla no es válido.");
            }
        }

        if(query.Round < 1)
        {
            notification.AddError("La ronda debe ser al menos 1.");
        }

        return (status, notification);
    }

    private bool CanConsultBattles(Guid actorId, Role actorRole, Tournament tournament)
    {
        return actorRole switch
        {
            Role.Administrator => true,
            Role.Organizer => tournament.Organizer.Id == actorId,
            Role.Player => enrollmentRepository.GetAll(new EnrollmentFilter(playerId: actorId, tournamentId: tournament.Id))
                .Any(enrollment => enrollment.Status is EnrollmentStatus.Accepted or EnrollmentStatus.Eliminated),
            _ => false
        };
    }

    private static Notification CannotConsultBattles()
    {
        var notification = new Notification();
        notification.AddError("El usuario no puede consultar las batallas de este torneo.",
            NotificationErrorKind.Forbidden);
        return notification;
    }

    private static BattleDetailResponse ToDetailResponse(Battle battle)
    {
        var launches = battle.Launches.OrderBy(launch => launch.TurnNumber).Select(ToLaunchResponse).ToList();
        return new BattleDetailResponse(battle.Id, battle.Round.Tournament.Id, battle.Round.Number,
            ToParticipant(battle.PlayerA), ToParticipant(battle.PlayerB), battle.Status.ToString(),
            battle.CurrentPlayer?.Id, battle.CurrentPlayer?.Nickname,
            battle.Winner?.Nickname, battle.Comment, battle.EloChangePlayerA, battle.EloChangePlayerB, launches);
    }

    private static BattleParticipantResponse ToParticipant(User player)
    {
        return new BattleParticipantResponse(player.Id, player.Nickname, player.Elo);
    }

    private static SkillLaunchResponse ToLaunchResponse(SkillLaunch launch)
    {
        return new SkillLaunchResponse(launch.Id, launch.TurnNumber, launch.Player.Nickname, launch.Skill.Id,
            launch.Skill.Name, launch.LaunchedAt);
    }

    private static BattleResponse ToResponse(Battle battle)
    {
        return new BattleResponse(battle.Id, battle.Round.Number, ToParticipant(battle.PlayerA),
            ToParticipant(battle.PlayerB), battle.Status.ToString(), battle.CurrentPlayer?.Nickname,
            battle.Winner?.Nickname);
    }
}
