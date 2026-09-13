using Domain.Entities;
using Domain.Enums;

namespace Domain.Tests;

[TestClass]

public class TournamentTest
{
    [TestMethod]
    public void Should_CreateTournamentAsOpen_When_TournamentIsCreated()
    {
        var organizer = new User("Ana", "Gomez", "ana@mail.com", "anag",
            "hashedPassword", new DateOnly(1990, 1, 1), Role.Organizer);

        var tournament = new Tournament("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            new DateTime(2026, 10, 1), new DateTime(2026, 10, 15), 16, organizer);

        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
    }

    [TestMethod]
    public void Should_GenerateDifferentIds_When_TwoTournamentsAreCreated()
    {
        var organizer = new User("Ana", "Gomez", "ana@mail.com", "anag",
            "hashedPassword", new DateOnly(1990, 1, 1), Role.Organizer);

        var tournament1 = new Tournament("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            new DateTime(2026, 10, 1), new DateTime(2026, 10, 15), 16, organizer);
        var tournament2 = new Tournament("TORNEO2", "Copa FarmeORT 2", "Another sample description",
            new DateTime(2026, 11, 1), new DateTime(2026, 11, 15), 16, organizer);

        Assert.AreNotEqual(tournament1.Id, tournament2.Id);
    }
}
