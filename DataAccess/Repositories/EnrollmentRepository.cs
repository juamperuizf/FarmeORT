using Domain.Entities;
using Domain.Enums;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class EnrollmentRepository(FarmeOrtDbContext context) : IEnrollmentRepository
{
    public async Task AddAsync(Enrollment enrollment)
    {
        context.Enrollments.Add(enrollment);
        await context.SaveChangesAsync();
    }

    public Task<Enrollment?> GetByIdAsync(Guid id)
    {
        throw new NotImplementedException();
    }

    public Task UpdateAsync(Enrollment enrollment)
    {
        throw new NotImplementedException();
    }

    public async Task<bool> ExistsAcceptedAsync(Guid playerId, Guid tournamentId)
    {
        return await context.Enrollments.AnyAsync(enrollment => enrollment.Player.Id == playerId
            && enrollment.Tournament.Id == tournamentId && enrollment.Status == EnrollmentStatus.Accepted);
    }

    public async Task<int> CountAcceptedAsync(Guid tournamentId)
    {
        return await context.Enrollments.CountAsync(enrollment => enrollment.Tournament.Id == tournamentId
            && enrollment.Status == EnrollmentStatus.Accepted);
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
