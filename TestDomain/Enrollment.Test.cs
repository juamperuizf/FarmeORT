using Domain.Entities;
using Domain.Enums;

namespace TestDomain;

[TestClass]
public class EnrollmentTest
{
    [TestMethod]
    public void Should_GenerateDifferentIds_When_TwoEnrollmentsAreCreated()
    {
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        var (organizer, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag",
            "hashedPassword", new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(player);
        Assert.IsNotNull(organizer);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            new DateTime(2026, 10, 1), new DateTime(2026, 10, 15), 16, organizer);
        Assert.IsNotNull(tournament);

        var enrollment1 = Enrollment.Create(player, tournament, new DateTime(2026, 9, 12, 14, 30, 0), false, 0, []).Enrollment!;
        var enrollment2 = Enrollment.Create(player, tournament, new DateTime(2026, 9, 12, 14, 31, 0), false, 0, []).Enrollment!;

        Assert.AreNotEqual(enrollment1.Id, enrollment2.Id);
    }

    [TestMethod]
    public void Should_CreateEnrollmentAsAccepted_When_EnrollmentIsCreated()
    {
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        var (organizer, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag",
            "hashedPassword", new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(player);
        Assert.IsNotNull(organizer);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            new DateTime(2026, 10, 1), new DateTime(2026, 10, 15), 16, organizer);
        Assert.IsNotNull(tournament);
        var registeredAt = new DateTime(2026, 9, 12, 14, 30, 0);

        var enrollment = Enrollment.Create(player, tournament, registeredAt, false, 0, []).Enrollment!;

        Assert.AreEqual(EnrollmentStatus.Accepted, enrollment.Status);
    }

    [TestMethod]
    public void Should_CreateInstanceWithDefaultValues_When_PrivateConstructorIsInvokedByEfCore()
    {
        var enrollment = (Enrollment)Activator.CreateInstance(typeof(Enrollment), nonPublic: true)!;

        Assert.AreEqual(Guid.Empty, enrollment.Id);
        Assert.IsNull(enrollment.Player);
    }
}
