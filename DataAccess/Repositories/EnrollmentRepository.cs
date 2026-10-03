using Domain.Entities;
using Domain.Enums;
using IDataAccess;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class EnrollmentRepository(FarmeOrtDbContext context) : IEnrollmentRepository
{
    public void Add(Enrollment enrollment)
    {
        context.Enrollments.Add(enrollment);
        context.SaveChanges();
    }

    public Enrollment? GetById(Guid id)
    {
        return context.Enrollments.Include(enrollment => enrollment.Player)
            .Include(enrollment => enrollment.Tournament)
            .SingleOrDefault(enrollment => enrollment.Id == id);
    }

    public void Update(Enrollment enrollment)
    {
        context.Entry(enrollment).Property(entry => entry.Status).IsModified = true;
        context.SaveChanges();
    }

    public IReadOnlyList<Enrollment> GetAll(EnrollmentFilter filter)
    {
        var enrollments = context.Enrollments.AsNoTracking().Include(enrollment => enrollment.Player)
            .Include(enrollment => enrollment.Tournament).AsQueryable();

        if(filter.PlayerId is not null)
        {
            enrollments = enrollments.Where(enrollment => enrollment.Player.Id == filter.PlayerId);
        }

        if(filter.OrganizerId is not null)
        {
            enrollments = enrollments.Where(enrollment => enrollment.Tournament.Organizer.Id == filter.OrganizerId);
        }

        if(filter.TournamentId is not null)
        {
            enrollments = enrollments.Where(enrollment => enrollment.Tournament.Id == filter.TournamentId);
        }

        if(filter.Status is not null)
        {
            enrollments = enrollments.Where(enrollment => enrollment.Status == filter.Status);
        }

        if(filter.DateFrom is not null)
        {
            enrollments = enrollments.Where(enrollment => enrollment.RegisteredAt >= filter.DateFrom);
        }

        if(filter.DateTo is not null)
        {
            enrollments = enrollments.Where(enrollment => enrollment.RegisteredAt <= filter.DateTo);
        }

        return enrollments.OrderByDescending(enrollment => enrollment.RegisteredAt)
            .ThenBy(enrollment => enrollment.Id).ToList();
    }

    public IReadOnlyList<Enrollment> GetByPlayerId(Guid playerId)
    {
        return context.Enrollments.AsNoTracking()
            .Include(enrollment => enrollment.Player)
            .Include(enrollment => enrollment.Tournament)
            .ThenInclude(tournament => tournament.RequiredSkills)
            .Where(enrollment => enrollment.Player.Id == playerId)
            .ToList();
    }

    public bool ExistsAccepted(Guid playerId, Guid tournamentId)
    {
        return context.Enrollments.Any(enrollment => enrollment.Player.Id == playerId
            && enrollment.Tournament.Id == tournamentId && enrollment.Status == EnrollmentStatus.Accepted);
    }

    public int CountAccepted(Guid tournamentId)
    {
        return context.Enrollments.Count(enrollment => enrollment.Tournament.Id == tournamentId
            && enrollment.Status == EnrollmentStatus.Accepted);
    }

    public IReadOnlyList<Enrollment> GetAcceptedByTournamentId(Guid tournamentId)
    {
        return context.Enrollments.Include(enrollment => enrollment.Player)
            .Include(enrollment => enrollment.Tournament)
            .Where(enrollment => enrollment.Tournament.Id == tournamentId
                && enrollment.Status == EnrollmentStatus.Accepted)
            .ToList();
    }

    public IReadOnlyList<User> GetAcceptedPlayersWithoutSkill(Guid tournamentId, Guid skillId)
    {
        return context.Enrollments
            .Where(enrollment => enrollment.Tournament.Id == tournamentId
                && enrollment.Status == EnrollmentStatus.Accepted
                && !context.PlayerSkills.Any(declaration => declaration.PlayerId == enrollment.Player.Id
                    && declaration.SkillId == skillId))
            .Select(enrollment => enrollment.Player)
            .ToList();
    }
}
