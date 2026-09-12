using Domain.Entities;
using Domain.Enums;

namespace Domain.Tests;

[TestClass]
public class Enrollment
{
    [TestMethod]
    public void Should_CreateEnrollmentAsAccepted_When_EnrollmentIsCreated()
    {
        var player = new User("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        var organizer = new User("Ana", "Gomez", "ana@mail.com", "anag",
            "hashedPassword", new DateOnly(1990, 1, 1), Role.Organizer);
        var tournament = new Tournament("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 15), 16, organizer);
        var enrolledAt = new DateTime(2026, 9, 12, 14, 30, 0);

        var enrollment = new Enrollment(player, tournament, enrolledAt);

        Assert.AreEqual(EnrollmentStatus.Accepted, enrollment.Status);
    }
}
