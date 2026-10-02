using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IBattleService
{
    (LaunchSkillResponse? Response, Notification Notification) LaunchSkill(Guid actorId, Guid battleId,
        LaunchSkillRequest request);

    (ResolveBattleResponse? Response, Notification Notification) ResolveBattle(Guid actorId, Guid battleId,
        ResolveBattleRequest request);
}
