using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;

namespace TestDomain;

[TestClass]
public class EnrollmentCancellationTests
{
    private static User CreateUser(Role role)
    {
        var (user, _) = User.Create("Ana", "Gomez", $"{role}@mail.com", $"user{role}", "hashed-value",
            new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        return user;
    }

    private static Enrollment CreateEnrollment()
    {
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, CreateUser(Role.Organizer));
        Assert.IsNotNull(tournament);
        return Enrollment.Create(CreateUser(Role.Player), tournament, DateTime.UtcNow, false, 0, []).Enrollment!;
    }

    [TestMethod]
    public void Should_KeepEnrollmentHistory_When_AcceptedEnrollmentIsCancelled()
    {
        var enrollment = CreateEnrollment();
        var id = enrollment.Id;
        var registeredAt = enrollment.RegisteredAt;

        var notification = enrollment.Cancel();

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(EnrollmentStatus.Cancelled, enrollment.Status);
        Assert.AreEqual(id, enrollment.Id);
        Assert.AreEqual(registeredAt, enrollment.RegisteredAt);
    }

    [TestMethod]
    [DataRow(EnrollmentStatus.Cancelled, TournamentStatus.Open)]
    [DataRow(EnrollmentStatus.Eliminated, TournamentStatus.Open)]
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.InProgress)]
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.Finished)]
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.Cancelled)]
    public void Should_RejectCancellation_When_EnrollmentOrTournamentStateIsInvalid(EnrollmentStatus status,
        TournamentStatus tournamentStatus)
    {
        var enrollment = CreateEnrollment();
        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(enrollment, status);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(enrollment.Tournament, tournamentStatus);

        var notification = enrollment.Cancel();

        Assert.IsTrue(notification.HasErrors);
        Assert.IsTrue(notification.Errors.All(error => error.Kind == NotificationErrorKind.Conflict));
        Assert.AreEqual(status, enrollment.Status);
    }
}
