using DataAccess;
using DataAccess.Repositories;
using Domain.Battles;
using Domain.Entities;
using Domain.Enums;
using Domain.Matchmaking;
using IDataAccess;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace TestDataAccess;

[TestClass]
public class BattleRepositoryTests
{
    [TestMethod]
    public void Should_PersistBattleEloAndElimination_When_ResolutionIsSaved()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var (battleId, _, _) = SeedBattle(context);
        var battles = new BattleRepository(context);
        var enrollments = new EnrollmentRepository(context);

        var battle = battles.GetById(battleId)!;
        var loserEnrollment = enrollments.GetAcceptedByTournamentId(battle.Round.Tournament.Id)
            .Single(enrollment => enrollment.Player.Id == battle.PlayerB.Id);
        Assert.IsFalse(battle.Resolve(battle.PlayerA.Id,
            "The opponent did not appear for the battle.", 16, -16).HasErrors);
        Assert.IsFalse(battle.PlayerA.UpdateElo(1216).HasErrors);
        Assert.IsFalse(battle.PlayerB.UpdateElo(1184).HasErrors);
        Assert.IsFalse(loserEnrollment.Eliminate().HasErrors);

        battles.SaveResolution();
        context.ChangeTracker.Clear();
        var saved = battles.GetById(battleId)!;
        var savedEnrollment = enrollments.GetById(loserEnrollment.Id)!;

        Assert.AreEqual(BattleStatus.Finished, saved.Status);
        Assert.AreEqual(saved.PlayerA.Id, saved.Winner!.Id);
        Assert.AreEqual("The opponent did not appear for the battle.", saved.Comment);
        Assert.AreEqual(16, saved.EloChangePlayerA);
        Assert.AreEqual(-16, saved.EloChangePlayerB);
        Assert.IsNull(saved.CurrentPlayer);
        Assert.AreEqual(1216, saved.PlayerA.Elo);
        Assert.AreEqual(1184, saved.PlayerB.Elo);
        Assert.AreEqual(EnrollmentStatus.Eliminated, savedEnrollment.Status);

        Assert.IsFalse(saved.PlayerA.UpdateElo(1300).HasErrors);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var historicalBattle = battles.GetById(battleId)!;
        Assert.AreEqual(1300, historicalBattle.PlayerA.Elo);
        Assert.AreEqual(16, historicalBattle.EloChangePlayerA);
        Assert.AreEqual(-16, historicalBattle.EloChangePlayerB);
    }

    [TestMethod]
    public void Should_PersistSkillLaunchAndNextTurn_When_BattleIsSaved()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var (battleId, startingPlayerId, skillId) = SeedBattle(context);
        var repository = new BattleRepository(context);

        var battle = repository.GetById(battleId);
        Assert.IsNotNull(battle);
        Assert.HasCount(1, battle.Round.Tournament.RequiredSkills);
        var loadedSkill = context.Skills.Single();
        var loadedDeclaration = context.PlayerSkills.Single();
        var (launch, notification) = battle.LaunchSkill(startingPlayerId, loadedSkill, loadedDeclaration,
            new DateTime(2026, 10, 2, 18, 0, 0, DateTimeKind.Utc));
        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(launch);

        repository.AddLaunch(launch);
        context.ChangeTracker.Clear();
        var saved = repository.GetById(battleId);

        Assert.IsNotNull(saved);
        Assert.HasCount(1, saved.Launches);
        Assert.AreEqual(1, saved.Launches[0].TurnNumber);
        Assert.AreEqual(startingPlayerId, saved.Launches[0].Player.Id);
        Assert.AreEqual(skillId, saved.Launches[0].Skill.Id);
        Assert.AreEqual(BattleStatus.Pending, saved.Status);
        Assert.AreNotEqual(startingPlayerId, saved.CurrentPlayer!.Id);
        Assert.AreEqual(1, context.SkillLaunches.Count());
    }

    [TestMethod]
    public void Should_ReturnLaunchedAtAsUtc_When_LaunchesAreReadBack()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var (battleId, startingPlayerId, _) = SeedBattle(context);
        var repository = new BattleRepository(context);
        var launchedAt = new DateTime(2026, 11, 11, 22, 2, 0, DateTimeKind.Utc);
        var (launch, _) = repository.GetById(battleId)!.LaunchSkill(startingPlayerId, context.Skills.Single(),
            context.PlayerSkills.Single(), launchedAt);
        repository.AddLaunch(launch!);
        context.ChangeTracker.Clear();

        var saved = repository.GetById(battleId)!.Launches.Single();

        Assert.AreEqual(DateTimeKind.Utc, saved.LaunchedAt.Kind);
        Assert.AreEqual(launchedAt, saved.LaunchedAt);
    }

    [TestMethod]
    public void Should_PersistArbitrationWithoutCurrentPlayer_When_EighthLaunchIsSaved()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var (battleId, _, _) = SeedBattle(context);
        var repository = new BattleRepository(context);
        var battle = repository.GetById(battleId)!;
        var skills = SeedDeclaredSkillsForBothPlayers(context, battle);

        for(var turn = 1; turn <= 8; turn++)
        {
            var player = battle.CurrentPlayer!;
            var skill = skills[(turn - 1) / 2];
            var declaration = context.PlayerSkills.Single(item =>
                item.PlayerId == player.Id && item.SkillId == skill.Id);
            var (launch, notification) = battle.LaunchSkill(player.Id, skill, declaration, DateTime.UtcNow);
            Assert.IsFalse(notification.HasErrors);
            Assert.IsNotNull(launch);
            repository.AddLaunch(launch);
        }

        context.ChangeTracker.Clear();
        var saved = repository.GetById(battleId);

        Assert.IsNotNull(saved);
        Assert.AreEqual(BattleStatus.Arbitration, saved.Status);
        Assert.IsNull(saved.CurrentPlayer);
        Assert.HasCount(8, saved.Launches);
    }

    [TestMethod]
    public void Should_ReturnOnlyBattlesOfTournament_When_RepositoryFiltersByTournament()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var first = SeedTwoRoundTournament(context, "TORNEO1", "first");
        SeedTwoRoundTournament(context, "TORNEO2", "second");
        var repository = new BattleRepository(context);

        var battles = repository.GetAll(new BattleFilter(first.TournamentId));

        CollectionAssert.AreEquivalent(first.BattleIds.ToList(), battles.Select(battle => battle.Id).ToList());
        CollectionAssert.AreEqual(new[] { 1, 1, 2 }, battles.Select(battle => battle.Round.Number).ToArray());
        Assert.IsTrue(battles.All(battle => battle.PlayerA.Nickname.StartsWith("first")
            && battle.PlayerB.Nickname.StartsWith("first")));
    }

    [TestMethod]
    public void Should_FilterBattlesByStatusRoundAndPlayer_When_FiltersAreGiven()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var seeded = SeedTwoRoundTournament(context, "TORNEO1", "first");
        var repository = new BattleRepository(context);
        var winnerId = seeded.FirstRoundWinnerIds[0];

        var pending = repository.GetAll(new BattleFilter(seeded.TournamentId, BattleStatus.Pending));
        var finished = repository.GetAll(new BattleFilter(seeded.TournamentId, BattleStatus.Finished));
        var secondRound = repository.GetAll(new BattleFilter(seeded.TournamentId, round: 2));
        var ofPlayer = repository.GetAll(new BattleFilter(seeded.TournamentId, playerId: winnerId));
        var combined = repository.GetAll(new BattleFilter(seeded.TournamentId, BattleStatus.Finished, 1, winnerId));
        var none = repository.GetAll(new BattleFilter(seeded.TournamentId, BattleStatus.Cancelled));

        CollectionAssert.AreEqual(new[] { seeded.SecondRoundBattleId }, pending.Select(battle => battle.Id).ToArray());
        CollectionAssert.AreEquivalent(seeded.FirstRoundBattleIds.ToList(), finished.Select(battle => battle.Id).ToList());
        CollectionAssert.AreEqual(new[] { seeded.SecondRoundBattleId }, secondRound.Select(battle => battle.Id).ToArray());
        Assert.HasCount(2, ofPlayer);
        Assert.IsTrue(ofPlayer.All(battle => battle.PlayerA.Id == winnerId || battle.PlayerB.Id == winnerId));
        Assert.HasCount(1, combined);
        Assert.AreEqual(1, combined.Single().Round.Number);
        Assert.IsEmpty(none);
    }

    [TestMethod]
    public void Should_LoadWinnerCommentAndCurrentPlayer_When_BattlesAreReadWithoutTracking()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var seeded = SeedTwoRoundTournament(context, "TORNEO1", "first");
        var repository = new BattleRepository(context);

        var battles = repository.GetAll(new BattleFilter(seeded.TournamentId));

        var finished = battles.Where(battle => battle.Status == BattleStatus.Finished).ToList();
        Assert.HasCount(2, finished);
        Assert.IsTrue(finished.All(battle => battle.Winner!.Id == battle.PlayerA.Id));
        Assert.IsTrue(finished.All(battle => battle.CurrentPlayer is null));
        var pending = battles.Single(battle => battle.Status == BattleStatus.Pending);
        Assert.IsNull(pending.Winner);
        Assert.IsNotNull(pending.CurrentPlayer);
        Assert.AreEqual(0, context.ChangeTracker.Entries().Count());
    }

    [TestMethod]
    public void Should_FilterOwnPendingTurnsAcrossTournaments_When_MyTurnIsRequested()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        SeedTwoRoundTournament(context, "OTHER", "unrelated");
        var player = CreateUser("turnPlayer", Role.Player);
        var organizer = CreateUser("turnOrganizer", Role.Organizer);
        var first = SeedRoundForPlayer(context, "FIRST", organizer, player, true);
        var second = SeedRoundForPlayer(context, "SECOND", organizer, player, true);
        var waiting = SeedRoundForPlayer(context, "WAITING", organizer, player, false);
        var finished = SeedRoundForPlayer(context, "FINISH", organizer, player, true);
        var cancelled = SeedRoundForPlayer(context, "CANCEL", organizer, player, true);
        var winner = finished.PlayerA.Id == player.Id ? finished.PlayerB : finished.PlayerA;
        Assert.IsFalse(finished.Resolve(winner.Id, "The opponent won the battle by decision.", 0, 0).HasErrors);
        var enrollment = finished.Round.Tournament.Enrollments.Single(item => item.Player.Id == player.Id);
        Assert.IsFalse(enrollment.Eliminate().HasErrors);
        var cancelledTournament = cancelled.Round.Tournament;
        Assert.IsFalse(cancelledTournament.Cancel(cancelledTournament.Enrollments).HasErrors);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var repository = new BattleRepository(context);

        var turns = repository.GetByParticipant(player.Id, true);
        var all = repository.GetByParticipant(player.Id, false);

        CollectionAssert.AreEquivalent(new[] { first.Id, second.Id }, turns.Select(battle => battle.Id).ToArray());
        CollectionAssert.AreEquivalent(new[] { first.Id, second.Id, waiting.Id, finished.Id },
            all.Select(battle => battle.Id).ToArray());
        Assert.AreEqual(2, turns.Select(battle => battle.Round.Tournament.Id).Distinct().Count());
        Assert.IsFalse(context.ChangeTracker.Entries().Any());
    }

    private static Battle SeedRoundForPlayer(FarmeOrtDbContext context, string code, User organizer, User player,
        bool starts)
    {
        var tournament = Tournament.Create(code, $"Tournament {code}", "Tournament for the battle turns test",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(14), 4, organizer, EloRule.StandardId).Tournament;
        Assert.IsNotNull(tournament);
        List<User> players = [player, .. Enumerable.Range(1, 3).Select(i => CreateUser($"{code}{i}", Role.Player))];
        foreach(var participant in players)
        {
            Assert.IsNotNull(Enrollment.Create(participant, tournament, DateTime.UtcNow, false,
                tournament.AcceptedEnrollmentsCount, []).Enrollment);
        }

        var matchmaking = new EloDescendingPairing();
        var selector = new Mock<IRandomPlayerSelector>(MockBehavior.Strict);
        foreach(var pair in matchmaking.Pair(players))
        {
            var chosen = (pair.PlayerA.Id == player.Id && !starts) || (pair.PlayerB.Id == player.Id && starts)
                ? pair.PlayerB
                : pair.PlayerA;
            selector.Setup(random => random.Select(pair.PlayerA, pair.PlayerB)).Returns(chosen);
        }

        var round = tournament.GenerateRound(players, matchmaking, selector.Object).Round!;
        context.Rounds.Add(round);
        context.Enrollments.AddRange(tournament.Enrollments);
        return round.Battles.Single(battle => battle.PlayerA.Id == player.Id || battle.PlayerB.Id == player.Id);
    }

    private sealed record SeededTournament(Guid TournamentId, IReadOnlyList<Guid> BattleIds,
        IReadOnlyList<Guid> FirstRoundBattleIds, Guid SecondRoundBattleId, IReadOnlyList<Guid> FirstRoundWinnerIds);

    private static SeededTournament SeedTwoRoundTournament(FarmeOrtDbContext context, string code, string prefix)
    {
        var organizer = CreateUser($"{prefix}organizer", Role.Organizer);
        var tournament = Tournament.Create(code, "Copa FarmeORT", "Tournament description for a battle",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(14), 4, organizer, EloRule.StandardId).Tournament!;
        var players = Enumerable.Range(1, 4).Select(number => CreateUser($"{prefix}player{number}", Role.Player))
            .ToList();
        var enrollments = players.Select(player => Enrollment.Create(player, tournament, DateTime.UtcNow,
            false, tournament.Enrollments.Count, []).Enrollment!).ToList();
        var selector = new Mock<IRandomPlayerSelector>();
        selector.Setup(random => random.Select(It.IsAny<User>(), It.IsAny<User>()))
            .Returns((User firstPlayer, User _) => firstPlayer);
        var firstRound = tournament.GenerateRound(players, new EloDescendingPairing(), selector.Object).Round!;
        foreach(var battle in firstRound.Battles)
        {
            Assert.IsFalse(battle.Resolve(battle.PlayerA.Id, "The opponent did not appear for the battle.",
                16, -16).HasErrors);
        }

        var winners = firstRound.Battles.Select(battle => battle.PlayerA).ToList();
        var secondRound = tournament.GenerateRound(winners, new EloDescendingPairing(), selector.Object).Round!;
        context.Rounds.AddRange(firstRound, secondRound);
        context.Enrollments.AddRange(enrollments);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var firstRoundIds = firstRound.Battles.Select(battle => battle.Id).ToList();
        return new SeededTournament(tournament.Id, [.. firstRoundIds, secondRound.Battles[0].Id], firstRoundIds,
            secondRound.Battles[0].Id, winners.Select(winner => winner.Id).ToList());
    }

    private static List<Skill> SeedDeclaredSkillsForBothPlayers(FarmeOrtDbContext context, Battle battle)
    {
        var skills = new List<Skill> { context.Skills.Single() };
        for(var number = 2; number <= 4; number++)
        {
            var skill = Skill.Create($"SKILL{number}", $"Skill {number}",
                "Skill description longer than twenty characters", "Meme", 3).Skill!;
            context.Skills.Add(skill);
            skills.Add(skill);
        }

        foreach(var player in new[] { battle.PlayerA, battle.PlayerB })
        {
            foreach(var skill in skills)
            {
                if(context.PlayerSkills.Any(item => item.PlayerId == player.Id && item.SkillId == skill.Id))
                {
                    continue;
                }

                context.PlayerSkills.Add(PlayerSkill.Create(player, skill, 2, new DateOnly(2026, 10, 2)).PlayerSkill!);
            }
        }

        context.SaveChanges();
        return skills;
    }

    [TestMethod]
    [DataRow(BattleStatus.Pending, true)]
    [DataRow(BattleStatus.Arbitration, true)]
    [DataRow(BattleStatus.Finished, false)]
    [DataRow(BattleStatus.Cancelled, false)]
    public void Should_ReturnOnlyUnresolvedBattlesOfPlayer_When_PlayerIdIsGiven(BattleStatus status, bool expected)
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var (battleId, _, _) = SeedBattle(context);
        var repository = new BattleRepository(context);
        var tracked = context.Battles.Include(battle => battle.PlayerA).Include(battle => battle.PlayerB)
            .Single(battle => battle.Id == battleId);
        var otherBattle = context.Battles.Single(battle => battle.Id != battleId);
        var participantId = tracked.PlayerA.Id;
        var outsiderId = context.Users.Where(user => user.Role == Role.Organizer).Select(user => user.Id).Single();
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(tracked, status);
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(otherBattle, BattleStatus.Finished);
        context.SaveChanges();
        context.ChangeTracker.Clear();

        var battles = repository.GetUnresolvedByPlayerId(participantId);

        if(expected)
        {
            Assert.HasCount(1, battles);
            Assert.AreEqual(battleId, battles.Single().Id);
            Assert.AreEqual("Copa FarmeORT", battles.Single().Round.Tournament.Name);
        }
        else
        {
            Assert.IsEmpty(battles);
        }

        Assert.IsEmpty(repository.GetUnresolvedByPlayerId(outsiderId));
    }

    private static (Guid BattleId, Guid PlayerId, Guid SkillId) SeedBattle(FarmeOrtDbContext context)
    {
        var organizer = CreateUser("organizer", Role.Organizer);
        var tournament = Tournament.Create("TORNEO1", "Copa FarmeORT", "Tournament description for a battle",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(14), 4, organizer, EloRule.StandardId).Tournament!;
        var skill = Skill.Create("SKILL1", "Skill One", "Skill description longer than twenty characters",
            "Meme", 3).Skill!;
        var players = Enumerable.Range(1, 4).Select(number => CreateUser($"player{number}", Role.Player)).ToList();
        var enrollments = players.Select(player => Enrollment.Create(player, tournament, DateTime.UtcNow,
            false, tournament.Enrollments.Count, []).Enrollment!).ToList();
        Assert.IsFalse(tournament.AddRequiredSkill(skill, []).HasErrors);
        var selector = new Mock<IRandomPlayerSelector>();
        selector.Setup(random => random.Select(It.IsAny<User>(), It.IsAny<User>()))
            .Returns((User first, User _) => first);
        var round = tournament.GenerateRound(players, new EloDescendingPairing(), selector.Object).Round!;
        var battleId = round.Battles[0].Id;
        var startingPlayerId = round.Battles[0].CurrentPlayer!.Id;
        var declaration = PlayerSkill.Create(round.Battles[0].CurrentPlayer!, skill, 2,
            new DateOnly(2026, 10, 2)).PlayerSkill!;
        context.Rounds.Add(round);
        context.Enrollments.AddRange(enrollments);
        context.PlayerSkills.Add(declaration);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        return (battleId, startingPlayerId, skill.Id);
    }

    private static User CreateUser(string nickname, Role role)
    {
        var user = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname,
            "hashed-value", new DateOnly(1990, 1, 1), role).User;
        Assert.IsNotNull(user);
        return user;
    }

    [TestMethod]
    public void Should_ExcludeSuspendedTournamentBattlesFromTurns_When_MyTurnIsRequested()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<FarmeOrtDbContext>().UseSqlite(connection).Options;
        using var context = new FarmeOrtDbContext(options);
        context.Database.EnsureCreated();
        var player = CreateUser("turnPlayer", Role.Player);
        var organizer = CreateUser("turnOrganizer", Role.Organizer);
        var active = SeedRoundForPlayer(context, "ACTIVE", organizer, player, true);
        var suspended = SeedRoundForPlayer(context, "PAUSED", organizer, player, true);
        Assert.IsFalse(suspended.Round.Tournament.Suspend("Corte de luz en el estadio").HasErrors);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var repository = new BattleRepository(context);

        var turns = repository.GetByParticipant(player.Id, true);
        var all = repository.GetByParticipant(player.Id, false);

        CollectionAssert.AreEqual(new[] { active.Id }, turns.Select(battle => battle.Id).ToArray());
        CollectionAssert.AreEquivalent(new[] { active.Id, suspended.Id }, all.Select(battle => battle.Id).ToArray());
        Assert.AreEqual(TournamentStatus.Suspended,
            all.Single(battle => battle.Id == suspended.Id).Round.Tournament.Status);
    }
}
