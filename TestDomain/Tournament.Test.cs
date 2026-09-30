using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;

namespace TestDomain;

[TestClass]
public class TournamentTest
{
    private static User CreateOrganizer()
    {
        var (organizer, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag",
            "hashedPassword", new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(organizer);
        return organizer;
    }

    private static (DateTime Start, DateTime End) ValidDates()
    {
        return (DateTime.Now.AddDays(7), DateTime.Now.AddDays(21));
    }

    [TestMethod]
    public void Should_CreateTournamentAsOpen_When_TournamentIsCreated()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(tournament);
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
        Assert.AreEqual(16, tournament.Capacity);
        Assert.AreEqual(organizer, tournament.Organizer);
    }

    [TestMethod]
    public void Should_CreateTournament_When_StartDateIsToday()
    {
        var organizer = CreateOrganizer();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", DateTime.Now.Date, DateTime.Now.AddDays(14), 16, organizer);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(tournament);
    }

    [TestMethod]
    public void Should_GenerateDifferentIds_When_TwoTournamentsAreCreated()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament1, _) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);
        var (tournament2, _) = Tournament.Create("TORNEO2", "Copa FarmeORT dos",
            "Otro torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsNotNull(tournament1);
        Assert.IsNotNull(tournament2);
        Assert.AreNotEqual(tournament1.Id, tournament2.Id);
    }

    [TestMethod]
    public void Should_ReturnOnlyEmptyError_When_CodeIsEmpty()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create(string.Empty, "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsNull(tournament);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("Code can't be null or empty.", notification.Errors[0].Message);
    }

    [TestMethod]
    public void Should_ReturnError_When_CodeIsShorterThanFiveCharacters()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("AB", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_CodeIsLongerThanTwentyCharacters()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO123456789012345", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_CodeIsNotAlphanumeric()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO 1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_NameIsShorterThanFiveCharacters()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_DescriptionIsShorterThanTwentyCharacters()
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT", "muy corta",
            start, end, 16, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_StartDateIsBeforeToday()
    {
        var organizer = CreateOrganizer();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", DateTime.Now.AddDays(-1), DateTime.Now.AddDays(21), 16,
            organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_EndDateIsNotAfterStartDate()
    {
        var organizer = CreateOrganizer();
        var start = DateTime.Now.AddDays(7);

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, start, 16, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    [DataRow(3)]
    [DataRow(15)]
    [DataRow(2)]
    [DataRow(128)]
    public void Should_ReturnError_When_CapacityIsNotAValidPowerOfTwoBetweenFourAndSixtyFour(int capacity)
    {
        var organizer = CreateOrganizer();
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, capacity, organizer);

        Assert.IsNull(tournament);
        Assert.IsTrue(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnError_When_OrganizerDoesNotHaveOrganizerRole()
    {
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(player);
        var (start, end) = ValidDates();

        var (tournament, notification) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, player);

        Assert.IsNull(tournament);
        Assert.AreEqual(1, notification.Errors.Count);
        Assert.AreEqual("Organizer must have the Organizer role.", notification.Errors[0].Message);
    }

    [TestMethod]
    public void Should_AccumulateAllErrors_When_MultipleFieldsAreInvalid()
    {
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(player);
        var invalidDate = DateTime.Now.AddDays(-1);

        var (tournament, notification) = Tournament.Create("AB", "Copa", "corta",
            invalidDate, invalidDate, 3, player);

        Assert.IsNull(tournament);
        Assert.AreEqual(7, notification.Errors.Count);
    }

    [TestMethod]
    public void Should_CreateInstanceWithDefaultValues_When_PrivateConstructorIsInvokedByEfCore()
    {
        var tournament = (Tournament)Activator.CreateInstance(typeof(Tournament), nonPublic: true)!;

        Assert.AreEqual(Guid.Empty, tournament.Id);
        Assert.AreEqual(string.Empty, tournament.Code);
    }

    private static Tournament CreateOpenTournament(User organizer)
    {
        var (start, end) = ValidDates();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT",
            "Torneo de prueba con descripcion valida", start, end, 16, organizer);
        Assert.IsNotNull(tournament);
        return tournament;
    }

    [TestMethod]
    public void Should_UpdateFieldsAndKeepCodeAndStatus_When_TournamentIsOpen()
    {
        var tournament = CreateOpenTournament(CreateOrganizer());
        var newOrganizer = CreateOrganizer();
        var start = DateTime.Now.AddDays(10);
        var end = DateTime.Now.AddDays(30);

        var notification = tournament.Update("Copa FarmeORT 2", "Descripcion actualizada del torneo valida", start,
            end, 32, newOrganizer);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual("Copa FarmeORT 2", tournament.Name);
        Assert.AreEqual("Descripcion actualizada del torneo valida", tournament.Description);
        Assert.AreEqual(start, tournament.StartDate);
        Assert.AreEqual(end, tournament.EndDate);
        Assert.AreEqual(32, tournament.Capacity);
        Assert.AreEqual(newOrganizer, tournament.Organizer);
        Assert.AreEqual("TORNEO1", tournament.Code);
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
    }

    [TestMethod]
    [DataRow(TournamentStatus.InProgress)]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Cancelled)]
    public void Should_ReturnConflictAndKeepData_When_TournamentIsNotOpen(TournamentStatus status)
    {
        var organizer = CreateOrganizer();
        var tournament = CreateOpenTournament(organizer);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);

        var notification = tournament.Update("Copa FarmeORT 2", "Descripcion actualizada del torneo valida",
            DateTime.Now.AddDays(10), DateTime.Now.AddDays(30), 32, CreateOrganizer());

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual("Only an open tournament can be modified.", notification.Errors.Single().Message);
        Assert.AreEqual("Copa FarmeORT", tournament.Name);
        Assert.AreEqual(16, tournament.Capacity);
        Assert.AreEqual(organizer, tournament.Organizer);
    }
}
