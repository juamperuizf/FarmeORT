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
    [DataRow("role", NotificationErrorKind.Forbidden)]
    [DataRow("InProgress", NotificationErrorKind.Conflict)]
    [DataRow("Finished", NotificationErrorKind.Conflict)]
    [DataRow("Cancelled", NotificationErrorKind.Conflict)]
    [DataRow("duplicate", NotificationErrorKind.Conflict)]
    [DataRow("full", NotificationErrorKind.Conflict)]
    [DataRow("missingSkill", NotificationErrorKind.Conflict)]
    public void Should_RejectEnrollment_When_RegistrationRulesAreNotSatisfied(string scenario,
        NotificationErrorKind expectedKind)
    {
        var player = CreateUser(scenario == "role" ? Role.Organizer : Role.Player);
        var status = Enum.TryParse<TournamentStatus>(scenario, out var parsed) ? parsed : TournamentStatus.Open;
        var tournament = CreateTournament(status);
        if(scenario == "missingSkill")
        {
            var (skill, _) = Skill.Create("SKILL1", "Skill Uno", "Sample skill description", "Meme", 3);
            Assert.IsNotNull(skill);
            tournament.AddRequiredSkill(skill, []);
        }

        var (enrollment, notification) = Enrollment.Create(player, tournament, DateTime.UtcNow,
            scenario == "duplicate", scenario == "full" ? 4 : 0, []);

        Assert.IsNull(enrollment);
        Assert.IsTrue(notification.HasErrors);
        Assert.IsTrue(notification.Errors.All(error => error.Kind == expectedKind));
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
