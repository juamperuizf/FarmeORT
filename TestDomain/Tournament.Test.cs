using Domain.Entities;
using Domain.Enums;

namespace TestDomain;

[TestClass]

public class TournamentTest
{
    [TestMethod]
    public void Should_CreateTournamentAsOpen_When_TournamentIsCreated()
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag",
            "hashedPassword", new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(organizer);

        var tournament = new Tournament("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            new DateTime(2026, 10, 1), new DateTime(2026, 10, 15), 16, organizer);

        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
    }

    [TestMethod]
    public void Should_GenerateDifferentIds_When_TwoTournamentsAreCreated()
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag",
            "hashedPassword", new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(organizer);

        var tournament1 = new Tournament("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            new DateTime(2026, 10, 1), new DateTime(2026, 10, 15), 16, organizer);
        var tournament2 = new Tournament("TORNEO2", "Copa FarmeORT 2", "Another sample description",
            new DateTime(2026, 11, 1), new DateTime(2026, 11, 15), 16, organizer);

        Assert.AreNotEqual(tournament1.Id, tournament2.Id);
    }

    [TestMethod]
    public void Should_CreateInstanceWithDefaultValues_When_PrivateConstructorIsInvokedByEfCore()
    {
        var tournament = (Tournament)Activator.CreateInstance(typeof(Tournament), nonPublic: true)!;

        Assert.AreEqual(Guid.Empty, tournament.Id);
        Assert.IsNull(tournament.Organizer);
    }
}
