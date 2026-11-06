using Domain.Enums;
using Domain.Shared.Validation;
using Models;

namespace IBusinessLogic;

public interface IBattleService
{
    (LaunchSkillResponse? Response, Notification Notification) LaunchSkill(Guid actorId, Guid battleId,
        LaunchSkillRequest request);

    (ResolveBattleResponse? Response, Notification Notification) ResolveBattle(Guid actorId, Guid battleId,
        ResolveBattleRequest request);

    (IReadOnlyList<BattleResponse>? Battles, Notification Notification) GetBattles(Guid actorId, Role actorRole,
        GetBattlesQuery query);

    IReadOnlyList<MyBattleResponse> GetMyBattles(Guid playerId, bool myTurn);

    (BattleDetailResponse? Battle, Notification Notification) GetBattle(Guid actorId, Role actorRole,
        Guid battleId);
}
