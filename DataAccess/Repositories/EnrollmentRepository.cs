using Domain.Entities;
using Domain.Enums;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class EnrollmentRepository(FarmeOrtDbContext context) : IEnrollmentRepository
{
    public async Task<IReadOnlyList<User>> GetAcceptedPlayersWithoutSkillAsync(Guid tournamentId, Guid skillId)
    {
        return await context.Enrollments
            .Where(enrollment => enrollment.Tournament.Id == tournamentId
                && enrollment.Status == EnrollmentStatus.Accepted
                && !context.PlayerSkills.Any(declaration => declaration.PlayerId == enrollment.Player.Id
                    && declaration.SkillId == skillId))
            .Select(enrollment => enrollment.Player)
            .ToListAsync();
    }
}
