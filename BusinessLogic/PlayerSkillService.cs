using Domain.Entities;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;

namespace BusinessLogic;

public class PlayerSkillService(IUserRepository userRepository, ISkillRepository skillRepository,
    IPlayerSkillRepository playerSkillRepository, IEnrollmentRepository enrollmentRepository) : IPlayerSkillService
{
    public (PlayerSkill? PlayerSkill, Notification Notification) DeclareSkill(Guid playerId,
        PlayerSkillRequest request)
    {
        var notification = new Notification();
        var player = userRepository.GetById(playerId);
        if(player is null)
        {
            notification.AddError("No se encontró el jugador.", NotificationErrorKind.NotFound);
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

        var (playerSkill, domainNotification) = PlayerSkill.Create(player, skill, request.MasteryLevel,
            DateOnly.FromDateTime(DateTime.UtcNow));
        if(domainNotification.HasErrors)
        {
            return (null, domainNotification);
        }

        if(playerSkillRepository.Exists(playerId, request.SkillId))
        {
            notification.AddError("La skill ya está declarada.", NotificationErrorKind.Conflict);
            return (null, notification);
        }

        playerSkillRepository.Add(playerSkill!);
        return (playerSkill, domainNotification);
    }

    public IReadOnlyList<PlayerSkill> GetSkills(Guid playerId)
    {
        return playerSkillRepository.GetByPlayerId(playerId);
    }

    public Notification RemoveSkill(Guid playerId, Guid skillId)
    {
        var notification = new Notification();
        var declaration = playerSkillRepository.GetByPlayerAndSkill(playerId, skillId);
        if(declaration is null)
        {
            notification.AddError("El jugador no tiene declarada la skill.", NotificationErrorKind.NotFound);
            return notification;
        }

        foreach(var enrollment in enrollmentRepository.GetByPlayerId(playerId))
        {
            notification.Merge(enrollment.ValidateSkillRemoval(skillId));
        }

        if(notification.HasErrors)
        {
            return notification;
        }

        playerSkillRepository.Remove(declaration);
        return notification;
    }
}
