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
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 16, organizer, EloRule.StandardId);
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
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.Open)]
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.InProgress)]
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.Finished)]
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.Cancelled)]
    [DataRow(EnrollmentStatus.Cancelled, TournamentStatus.Open)]
    [DataRow(EnrollmentStatus.Eliminated, TournamentStatus.InProgress)]
    public void Should_LoadOwnEnrollmentsWithRequiredSkills_When_QueryingByPlayer(EnrollmentStatus status,
        TournamentStatus tournamentStatus)
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var otherPlayer = AddUser("other@mail.com", "otherp", Role.Player);
        var tournament = AddTournament(organizer);
        var skill = AddSkill();
        Assert.IsFalse(tournament.AddRequiredSkill(skill, []).HasErrors);
        var enrollment = Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, [skill]).Enrollment!;
        var otherEnrollment = Enrollment.Create(otherPlayer, tournament, DateTime.UtcNow, false, 1, [skill]).Enrollment!;
        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(enrollment, status);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, tournamentStatus);
        skill.Deactivate();
        _context.Enrollments.AddRange(enrollment, otherEnrollment);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();

        var enrollments = _repository.GetByPlayerId(player.Id);

        Assert.HasCount(1, enrollments);
        Assert.AreEqual(enrollment.Id, enrollments[0].Id);
        Assert.AreEqual(player.Id, enrollments[0].Player.Id);
        Assert.AreEqual(status, enrollments[0].Status);
        Assert.AreEqual(tournamentStatus, enrollments[0].Tournament.Status);
        Assert.AreEqual(skill.Id, enrollments[0].Tournament.RequiredSkills.Single().Id);
        Assert.IsFalse(enrollments[0].Tournament.RequiredSkills.Single().IsActive);
    }

    [TestMethod]
    public void Should_ReturnEmptyList_When_PlayerHasNoEnrollments()
    {
        Assert.IsEmpty(_repository.GetByPlayerId(Guid.NewGuid()));
    }

    [TestMethod]
    public void Should_ReturnRegisteredAtAsUtc_When_EnrollmentsAreReadBack()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var registeredAt = new DateTime(2026, 11, 11, 19, 14, 0, DateTimeKind.Utc);
        var enrollment = Enrollment.Create(player, AddTournament(organizer), registeredAt, false, 0, []).Enrollment!;
        _context.Enrollments.Add(enrollment);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();

        var stored = _repository.GetByPlayerId(player.Id).Single();

        Assert.AreEqual(DateTimeKind.Utc, stored.RegisteredAt.Kind);
        Assert.AreEqual(registeredAt, stored.RegisteredAt);
    }

    [TestMethod]
    public void Should_ApplyAllFilters_When_EnrollmentsAreQueried()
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
        _context.SaveChanges();
        _context.Entry(player).Property(user => user.Elo).CurrentValue = 1500;
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
        var filter = new EnrollmentFilter(player.Id, organizer.Id, tournament.Id, EnrollmentStatus.Accepted,
            targetDate, targetDate);

        var result = _repository.GetAll(filter);

        Assert.AreEqual(target.Id, result.Single().Id);
        Assert.AreEqual(player.Nickname, result.Single().Player.Nickname);
        Assert.AreEqual(1500, result.Single().Player.Elo);
        Assert.AreEqual(tournament.Name, result.Single().Tournament.Name);
        var outsideScope = _repository.GetAll(new EnrollmentFilter(organizerId: organizer.Id,
            tournamentId: otherTournament.Id));
        Assert.IsEmpty(outsideScope);
        Assert.HasCount(4, _repository.GetAll(new EnrollmentFilter()));
        Assert.HasCount(3, _repository.GetAll(new EnrollmentFilter(playerId: player.Id)));
        Assert.HasCount(3, _repository.GetAll(new EnrollmentFilter(organizerId: organizer.Id)));
        Assert.AreEqual(cancelled.Id,
            _repository.GetAll(new EnrollmentFilter(status: EnrollmentStatus.Cancelled)).Single().Id);
    }

    [TestMethod]
    public void Should_RejectSecondAcceptedEnrollment_When_PlayerAndTournamentAreRepeated()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var tournament = AddTournament(organizer);
        var first = Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []).Enrollment!;
        _repository.Add(first);
        var second = Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []).Enrollment!;

        Assert.Throws<DbUpdateException>(() => _repository.Add(second));

        _context.ChangeTracker.Clear();
        Assert.AreEqual(1, _repository.CountAccepted(tournament.Id));
    }

    [TestMethod]
    public void Should_KeepCancelledHistory_When_PlayerEnrollsAgain()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var tournament = AddTournament(organizer);
        var enrollment = Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []).Enrollment!;
        _repository.Add(enrollment);
        _context.ChangeTracker.Clear();
        var loaded = _repository.GetById(enrollment.Id);
        Assert.IsNotNull(loaded);
        Assert.IsFalse(loaded.Cancel().HasErrors);
        _repository.Update(loaded);
        _context.ChangeTracker.Clear();
        var history = _repository.GetById(enrollment.Id);
        Assert.IsNotNull(history);
        Assert.AreEqual(EnrollmentStatus.Cancelled, history.Status);
        Assert.AreEqual(enrollment.RegisteredAt, history.RegisteredAt);
        Assert.AreEqual(0, _repository.CountAccepted(tournament.Id));
        Assert.IsFalse(_repository.ExistsAccepted(player.Id, tournament.Id));

        var next = Enrollment.Create(history.Player, history.Tournament, DateTime.UtcNow, false, 0, []).Enrollment!;
        _repository.Add(next);
        _context.ChangeTracker.Clear();

        Assert.AreNotEqual(enrollment.Id, next.Id);
        Assert.AreEqual(2, _context.Enrollments.Count());
        Assert.AreEqual(1, _repository.CountAccepted(tournament.Id));
        Assert.AreEqual(EnrollmentStatus.Cancelled, _repository.GetById(enrollment.Id)!.Status);
    }

    [TestMethod]
    public void Should_SaveEnrollmentAndCountAccepted_When_EnrollmentIsAdded()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var tournament = AddTournament(organizer);
        _context.SaveChanges();
        var (enrollment, _) = Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []);
        Assert.IsNotNull(enrollment);

        _repository.Add(enrollment);
        _context.ChangeTracker.Clear();

        Assert.AreEqual(1, _repository.CountAccepted(tournament.Id));
        Assert.IsTrue(_repository.ExistsAccepted(player.Id, tournament.Id));
        Assert.AreEqual(enrollment.Id, _context.Enrollments.Single().Id);
    }

    [TestMethod]
    public void Should_ReturnAcceptedPlayer_When_PlayerLacksTheSkill()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var tournament = AddTournament(organizer);
        var skill = AddSkill();
        _context.Enrollments.Add(Enrollment.Create(player, tournament, DateTime.Now, false, 0, []).Enrollment!);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();

        var players = _repository.GetAcceptedPlayersWithoutSkill(tournament.Id, skill.Id);

        Assert.AreEqual(player.Id, players.Single().Id);
    }

    [TestMethod]
    public void Should_ExcludePlayer_When_PlayerAlreadyDeclaredTheSkill()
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
        _context.SaveChanges();
        _context.ChangeTracker.Clear();

        var players = _repository.GetAcceptedPlayersWithoutSkill(tournament.Id, skill.Id);

        Assert.AreEqual(without.Id, players.Single().Id);
    }

    [TestMethod]
    [DataRow(EnrollmentStatus.Cancelled)]
    [DataRow(EnrollmentStatus.Eliminated)]
    public void Should_ExcludePlayer_When_EnrollmentIsNotAccepted(EnrollmentStatus status)
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var tournament = AddTournament(organizer);
        var skill = AddSkill();
        var enrollment = Enrollment.Create(player, tournament, DateTime.Now, false, 0, []).Enrollment!;
        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(enrollment, status);
        _context.Enrollments.Add(enrollment);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();

        var players = _repository.GetAcceptedPlayersWithoutSkill(tournament.Id, skill.Id);

        Assert.IsEmpty(players);
    }

    [TestMethod]
    public void Should_ExcludePlayer_When_EnrollmentBelongsToAnotherTournament()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var player = AddUser("bruno@mail.com", "brunop", Role.Player);
        var tournament = AddTournament(organizer, "TORNEO1");
        var other = AddTournament(organizer, "TORNEO2");
        var skill = AddSkill();
        _context.Enrollments.Add(Enrollment.Create(player, other, DateTime.Now, false, 0, []).Enrollment!);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();

        var players = _repository.GetAcceptedPlayersWithoutSkill(tournament.Id, skill.Id);

        Assert.IsEmpty(players);
    }

    [TestMethod]
    public void Should_ReturnOnlyTrackedAcceptedEnrollmentsOfTournament_When_QueryingForCancellation()
    {
        var organizer = AddUser("org@mail.com", "orgg", Role.Organizer);
        var accepted = AddUser("bruno@mail.com", "brunop", Role.Player);
        var cancelled = AddUser("cancelled@mail.com", "cancelledp", Role.Player);
        var eliminated = AddUser("eliminated@mail.com", "eliminatedp", Role.Player);
        var other = AddUser("other@mail.com", "otherp", Role.Player);
        var tournament = AddTournament(organizer, "TORNEO1");
        var otherTournament = AddTournament(organizer, "TORNEO2");
        var acceptedEnrollment = Enrollment.Create(accepted, tournament, DateTime.Now, false, 0, []).Enrollment!;
        var cancelledEnrollment = Enrollment.Create(cancelled, tournament, DateTime.Now, false, 1, []).Enrollment!;
        var eliminatedEnrollment = Enrollment.Create(eliminated, tournament, DateTime.Now, false, 2, []).Enrollment!;
        var otherEnrollment = Enrollment.Create(other, otherTournament, DateTime.Now, false, 0, []).Enrollment!;
        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(cancelledEnrollment,
            EnrollmentStatus.Cancelled);
        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(eliminatedEnrollment,
            EnrollmentStatus.Eliminated);
        _context.Enrollments.AddRange(acceptedEnrollment, cancelledEnrollment, eliminatedEnrollment, otherEnrollment);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();

        var enrollments = _repository.GetAcceptedByTournamentId(tournament.Id);

        Assert.AreEqual(acceptedEnrollment.Id, enrollments.Single().Id);
        Assert.AreEqual(EntityState.Unchanged, _context.Entry(enrollments.Single()).State);
    }
}
