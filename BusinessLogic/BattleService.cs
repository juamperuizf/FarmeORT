using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class BattleService(IBattleRepository battleRepository, ISkillRepository skillRepository,
    IPlayerSkillRepository playerSkillRepository) : IBattleService
{
    public (ResolveBattleResponse? Response, Notification Notification) ResolveBattle(Guid actorId, Guid battleId,
        ResolveBattleRequest request)
    {
        var notification = new Notification();
        var battle = battleRepository.GetById(battleId);
        if(battle is null)
        {
            notification.AddError("Battle was not found.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        if(battle.Round.Tournament.Organizer.Id != actorId)
        {
            notification.AddError("Only the tournament organizer can resolve this battle.",
                NotificationErrorKind.Forbidden);
            return (null, notification);
        }

        throw new NotImplementedException();
    }

    public (LaunchSkillResponse? Response, Notification Notification) LaunchSkill(Guid actorId, Guid battleId,
        LaunchSkillRequest request)
    {
        var notification = new Notification();
        var battle = battleRepository.GetById(battleId);
        if(battle is null)
        {
            notification.AddError("Battle was not found.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        if(request.SkillId == Guid.Empty)
        {
            notification.AddError("Skill id can't be empty.");
            return (null, notification);
        }

        var skill = skillRepository.GetById(request.SkillId);
        if(skill is null)
        {
            notification.AddError("Skill was not found.", NotificationErrorKind.NotFound);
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
        return (new LaunchSkillResponse(launch!.TurnNumber, battle.Status.ToString(),
            battle.CurrentPlayer?.Nickname), notification);
    }
}
