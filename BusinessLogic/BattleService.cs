using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class BattleService(IBattleRepository battleRepository, ISkillRepository skillRepository,
    IPlayerSkillRepository playerSkillRepository) : IBattleService
{
    public (LaunchSkillResponse? Response, Notification Notification) LaunchSkill(Guid actorId, Guid battleId,
        LaunchSkillRequest request)
    {
        _ = battleRepository.GetById(battleId);
        _ = skillRepository.GetById(request.SkillId);
        _ = playerSkillRepository.GetByPlayerAndSkill(actorId, request.SkillId);
        throw new NotImplementedException();
    }
}
