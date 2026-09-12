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
}
