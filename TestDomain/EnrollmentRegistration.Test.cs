using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;

namespace TestDomain;

[TestClass]
public class EnrollmentRegistrationTests
{
    private static User CreateUser(Role role)
    {
        var (user, _) = User.Create("Ana", "Gomez", $"{role}@mail.com", $"user{role}", "hashed-value",
            new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        return user;
    }

    private static Tournament CreateTournament(TournamentStatus status = TournamentStatus.Open)
    {
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, CreateUser(Role.Organizer));
        Assert.IsNotNull(tournament);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);
        return tournament;
    }

    [TestMethod]
    public void Should_CreateAcceptedEnrollment_When_RegistrationRulesAreSatisfied()
    {
        var player = CreateUser(Role.Player);
        var tournament = CreateTournament();
        var registeredAt = DateTime.UtcNow;

        var (enrollment, notification) = Enrollment.Create(player, tournament, registeredAt, false, 3, []);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(enrollment);
        Assert.AreEqual(EnrollmentStatus.Accepted, enrollment.Status);
        Assert.AreEqual(registeredAt, enrollment.RegisteredAt);
        Assert.AreEqual(player, enrollment.Player);
        Assert.AreEqual(tournament, enrollment.Tournament);
    }
}
