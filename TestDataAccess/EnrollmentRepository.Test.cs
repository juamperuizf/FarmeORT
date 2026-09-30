using DataAccess;
using DataAccess.Repositories;
using Domain.Entities;
using Domain.Enums;
using IDataAccess;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TestDataAccess;

[TestClass]
public class EnrollmentRepositoryTests
{
    private SqliteConnection _connection = null!;
    private FarmeOrtDbContext _context = null!;
    private EnrollmentRepository _repository = null!;

    [TestInitialize]
    public void SetUp()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(_connection).Options;
        _context = new FarmeOrtDbContext(options);
        _context.Database.EnsureCreated();
        _repository = new EnrollmentRepository(_context);
    }

    [TestCleanup]
    public void TearDown()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private User AddUser(string email, string nickname, Role role)
    {
        var (user, _) = User.Create("Ana", "Gomez", email, nickname, "hashed-value", new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        _context.Users.Add(user);
        return user;
    }

    private Tournament AddTournament(User organizer, string code = "TORNEO1")
    {
        var (tournament, _) = Tournament.Create(code, "Copa FarmeORT", "Torneo de prueba con descripcion valida",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer);
        Assert.IsNotNull(tournament);
        _context.Tournaments.Add(tournament);
        return tournament;
    }

    private Skill AddSkill()
    {
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        _context.Skills.Add(skill);
        return skill;
    }

    [TestMethod]
    public async Task Should_ApplyAllFilters_When_EnrollmentsAreQueried()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var otherOrganizer = AddUser("otherorg@mail.com", "otherorg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var otherPlayer = AddUser("carla@mail.com", "carlal", Role.Player);
        var tournament = AddTournament(organizer, "TORNEO1");
        var otherTournament = AddTournament(otherOrganizer, "TORNEO2");
        var targetDate = new DateTime(2026, 9, 2, 12, 0, 0);
        var target = Enrollment.Create(player, tournament, targetDate, false, 0, []).Enrollment!;
        var cancelled = Enrollment.Create(player, tournament, targetDate.AddDays(1), false, 0, []).Enrollment!;
        cancelled.Cancel();
        _context.Enrollments.AddRange(target, cancelled,
            Enrollment.Create(otherPlayer, tournament, targetDate, false, 0, []).Enrollment!,
            Enrollment.Create(player, otherTournament, targetDate, false, 0, []).Enrollment!);
        await _context.SaveChangesAsync();
        _context.Entry(player).Property(user => user.Elo).CurrentValue = 1500;
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
        var filter = new EnrollmentFilter(player.Id, organizer.Id, tournament.Id, EnrollmentStatus.Accepted,
            targetDate, targetDate);

        var result = await _repository.GetAllAsync(filter);

        Assert.AreEqual(target.Id, result.Single().Id);
        Assert.AreEqual(player.Nickname, result.Single().Player.Nickname);
        Assert.AreEqual(1500, result.Single().Player.Elo);
        Assert.AreEqual(tournament.Name, result.Single().Tournament.Name);
        var outsideScope = await _repository.GetAllAsync(new EnrollmentFilter(organizerId: organizer.Id,
            tournamentId: otherTournament.Id));
        Assert.IsEmpty(outsideScope);
        Assert.HasCount(4, await _repository.GetAllAsync(new EnrollmentFilter()));
        Assert.HasCount(3, await _repository.GetAllAsync(new EnrollmentFilter(playerId: player.Id)));
        Assert.HasCount(3, await _repository.GetAllAsync(new EnrollmentFilter(organizerId: organizer.Id)));
        Assert.AreEqual(cancelled.Id,
            (await _repository.GetAllAsync(new EnrollmentFilter(status: EnrollmentStatus.Cancelled))).Single().Id);
    }

    [TestMethod]
    public async Task Should_RejectSecondAcceptedEnrollment_When_PlayerAndTournamentAreRepeated()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var tournament = AddTournament(organizer);
        var first = Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []).Enrollment!;
        await _repository.AddAsync(first);
        var second = Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []).Enrollment!;

        await Assert.ThrowsAsync<DbUpdateException>(() => _repository.AddAsync(second));

        _context.ChangeTracker.Clear();
        Assert.AreEqual(1, await _repository.CountAcceptedAsync(tournament.Id));
    }

    [TestMethod]
    public async Task Should_KeepCancelledHistory_When_PlayerEnrollsAgain()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var tournament = AddTournament(organizer);
        var enrollment = Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []).Enrollment!;
        await _repository.AddAsync(enrollment);
        _context.ChangeTracker.Clear();
        var loaded = await _repository.GetByIdAsync(enrollment.Id);
        Assert.IsNotNull(loaded);
        Assert.IsFalse(loaded.Cancel().HasErrors);
        await _repository.UpdateAsync(loaded);
        _context.ChangeTracker.Clear();
        var history = await _repository.GetByIdAsync(enrollment.Id);
        Assert.IsNotNull(history);
        Assert.AreEqual(EnrollmentStatus.Cancelled, history.Status);
        Assert.AreEqual(enrollment.RegisteredAt, history.RegisteredAt);
        Assert.AreEqual(0, await _repository.CountAcceptedAsync(tournament.Id));
        Assert.IsFalse(await _repository.ExistsAcceptedAsync(player.Id, tournament.Id));

        var next = Enrollment.Create(history.Player, history.Tournament, DateTime.UtcNow, false, 0, []).Enrollment!;
        await _repository.AddAsync(next);
        _context.ChangeTracker.Clear();

        Assert.AreNotEqual(enrollment.Id, next.Id);
        Assert.AreEqual(2, await _context.Enrollments.CountAsync());
        Assert.AreEqual(1, await _repository.CountAcceptedAsync(tournament.Id));
        Assert.AreEqual(EnrollmentStatus.Cancelled, (await _repository.GetByIdAsync(enrollment.Id))!.Status);
    }

    [TestMethod]
    public async Task Should_SaveEnrollmentAndCountAccepted_When_EnrollmentIsAdded()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var tournament = AddTournament(organizer);
        await _context.SaveChangesAsync();
        var (enrollment, _) = Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []);
        Assert.IsNotNull(enrollment);

        await _repository.AddAsync(enrollment);
        _context.ChangeTracker.Clear();

        Assert.AreEqual(1, await _repository.CountAcceptedAsync(tournament.Id));
        Assert.IsTrue(await _repository.ExistsAcceptedAsync(player.Id, tournament.Id));
        Assert.AreEqual(enrollment.Id, (await _context.Enrollments.SingleAsync()).Id);
    }

    [TestMethod]
    public async Task Should_ReturnAcceptedPlayer_When_PlayerLacksTheSkill()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var tournament = AddTournament(organizer);
        var skill = AddSkill();
        _context.Enrollments.Add(Enrollment.Create(player, tournament, DateTime.Now, false, 0, []).Enrollment!);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var players = await _repository.GetAcceptedPlayersWithoutSkillAsync(tournament.Id, skill.Id);

        Assert.AreEqual(player.Id, players.Single().Id);
    }

    [TestMethod]
    public async Task Should_ExcludePlayer_When_PlayerAlreadyDeclaredTheSkill()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var withSkill = AddUser("bruno@mail.com", "brunop", Role.Player);
        var without = AddUser("carla@mail.com", "carlal", Role.Player);
        var tournament = AddTournament(organizer);
        var skill = AddSkill();
        var (declaration, _) = PlayerSkill.Create(withSkill, skill, 3, new DateOnly(2026, 9, 1));
        Assert.IsNotNull(declaration);
        _context.PlayerSkills.Add(declaration);
        _context.Enrollments.Add(Enrollment.Create(withSkill, tournament, DateTime.Now, false, 0, []).Enrollment!);
        _context.Enrollments.Add(Enrollment.Create(without, tournament, DateTime.Now, false, 0, []).Enrollment!);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var players = await _repository.GetAcceptedPlayersWithoutSkillAsync(tournament.Id, skill.Id);

        Assert.AreEqual(without.Id, players.Single().Id);
    }

    [TestMethod]
    [DataRow(EnrollmentStatus.Cancelled)]
    [DataRow(EnrollmentStatus.Eliminated)]
    public async Task Should_ExcludePlayer_When_EnrollmentIsNotAccepted(EnrollmentStatus status)
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var tournament = AddTournament(organizer);
        var skill = AddSkill();
        var enrollment = Enrollment.Create(player, tournament, DateTime.Now, false, 0, []).Enrollment!;
        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(enrollment, status);
        _context.Enrollments.Add(enrollment);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var players = await _repository.GetAcceptedPlayersWithoutSkillAsync(tournament.Id, skill.Id);

        Assert.IsEmpty(players);
    }

    [TestMethod]
    public async Task Should_ExcludePlayer_When_EnrollmentBelongsToAnotherTournament()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var tournament = AddTournament(organizer, "TORNEO1");
        var other = AddTournament(organizer, "TORNEO2");
        var skill = AddSkill();
        _context.Enrollments.Add(Enrollment.Create(player, other, DateTime.Now, false, 0, []).Enrollment!);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var players = await _repository.GetAcceptedPlayersWithoutSkillAsync(tournament.Id, skill.Id);

        Assert.IsEmpty(players);
    }
}
