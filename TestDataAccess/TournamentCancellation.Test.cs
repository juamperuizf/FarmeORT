using DataAccess;
using DataAccess.Repositories;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TestDataAccess;

[TestClass]
public class TournamentCancellationTests
{
    private SqliteConnection _connection = null!;
    private FarmeOrtDbContext _context = null!;
    private TournamentRepository _tournamentRepository = null!;
    private EnrollmentRepository _enrollmentRepository = null!;
    private Tournament _tournament = null!;

    [TestInitialize]
    public void SetUp()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(_connection).Options;
        _context = new FarmeOrtDbContext(options);
        _context.Database.EnsureCreated();
        _tournamentRepository = new TournamentRepository(_context);
        _enrollmentRepository = new EnrollmentRepository(_context);
        _tournament = SeedTournamentWithTwoAcceptedEnrollments();
    }

    [TestCleanup]
    public void TearDown()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [TestMethod]
    public void Should_PersistTournamentAndEnrollmentsTogether_When_CancellationIsSaved()
    {
        var tournament = _tournamentRepository.GetById(_tournament.Id)!;
        var accepted = _enrollmentRepository.GetAcceptedByTournamentId(_tournament.Id);

        var notification = tournament.Cancel(accepted);
        _tournamentRepository.Update(tournament);
        _context.ChangeTracker.Clear();

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(TournamentStatus.Cancelled, _context.Tournaments.Single().Status);
        Assert.IsTrue(_context.Enrollments.All(enrollment => enrollment.Status == EnrollmentStatus.Cancelled));
        Assert.AreEqual(2, _context.Enrollments.Count());
    }

    [TestMethod]
    public void Should_NotPersistAnyChange_When_SaveChangesFailsDuringCancellation()
    {
        var tournament = _tournamentRepository.GetById(_tournament.Id)!;
        var accepted = _enrollmentRepository.GetAcceptedByTournamentId(_tournament.Id);
        tournament.Cancel(accepted);
        _context.Users.Add(DuplicateOfAnExistingUser());

        Assert.Throws<DbUpdateException>(() => _tournamentRepository.Update(tournament));
        _context.ChangeTracker.Clear();

        Assert.AreEqual(TournamentStatus.Open, _context.Tournaments.Single().Status);
        Assert.IsTrue(_context.Enrollments.All(enrollment => enrollment.Status == EnrollmentStatus.Accepted));
    }

    private static User CreateUser(string email, string nickname, Role role)
    {
        var (user, _) = User.Create("Ana", "Gomez", email, nickname, "hashed-value", new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        return user;
    }

    private static User DuplicateOfAnExistingUser()
    {
        return CreateUser("bruno@mail.com", "duplicatep", Role.Player);
    }

    private Tournament SeedTournamentWithTwoAcceptedEnrollments()
    {
        var organizer = CreateUser("org@mail.com", "orgg", Role.Organizer);
        var first = CreateUser("bruno@mail.com", "brunop", Role.Player);
        var second = CreateUser("luis@mail.com", "luisp", Role.Player);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer);
        Assert.IsNotNull(tournament);
        _context.Tournaments.Add(tournament);
        _context.Enrollments.Add(Enrollment.Create(first, tournament, DateTime.UtcNow, false, 0, []).Enrollment!);
        _context.Enrollments.Add(Enrollment.Create(second, tournament, DateTime.UtcNow, false, 1, []).Enrollment!);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
        return tournament;
    }
}
