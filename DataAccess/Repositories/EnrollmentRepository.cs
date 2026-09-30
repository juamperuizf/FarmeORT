using Domain.Entities;
using Domain.Enums;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class EnrollmentRepository(FarmeOrtDbContext context) : IEnrollmentRepository
{
    public Task AddAsync(Enrollment enrollment)
    {
        throw new NotImplementedException();
    }

    public Task<bool> ExistsAcceptedAsync(Guid playerId, Guid tournamentId)
    {
        throw new NotImplementedException();
    }

    public Task<int> CountAcceptedAsync(Guid tournamentId)
    {
        throw new NotImplementedException();
    }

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
