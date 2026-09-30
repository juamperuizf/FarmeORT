using Domain.Entities;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class PlayerSkillService(IUserRepository userRepository, ISkillRepository skillRepository,
    IPlayerSkillRepository playerSkillRepository) : IPlayerSkillService
{
    public async Task<(PlayerSkill? PlayerSkill, Notification Notification)> DeclareSkill(Guid playerId,
        PlayerSkillRequest request)
    {
        var notification = new Notification();
        var player = await userRepository.GetByIdAsync(playerId);
        if(player is null)
        {
            notification.AddError("Player was not found.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        var skill = await skillRepository.GetByIdAsync(request.SkillId);
        if(skill is null)
        {
            notification.AddError("Skill was not found.", NotificationErrorKind.NotFound);
            return (null, notification);
        }

        var (playerSkill, domainNotification) = PlayerSkill.Create(player, skill, request.MasteryLevel,
            DateOnly.FromDateTime(DateTime.UtcNow));
        if(domainNotification.HasErrors)
        {
            return (null, domainNotification);
        }

        if(await playerSkillRepository.ExistsAsync(playerId, request.SkillId))
        {
            notification.AddError("Skill is already declared.", NotificationErrorKind.Conflict);
            return (null, notification);
        }

        await playerSkillRepository.AddAsync(playerSkill!);
        return (playerSkill, domainNotification);
    }

    public async Task<IReadOnlyList<PlayerSkill>> GetSkills(Guid playerId)
    {
        return await playerSkillRepository.GetByPlayerIdAsync(playerId);
    }
}
