using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IDataAccess;
using Models;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class AuditServiceTests
{
    private static readonly DateTime From = new(2026, 10, 23, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime To = new(2026, 10, 23, 10, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IAuditRepository> _auditRepository = new(MockBehavior.Strict);

    private AuditService CreateService()
    {
        return new AuditService(_auditRepository.Object);
    }

    private static User CreateActor()
    {
        var (user, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag", "hashed-value",
            new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(user);
        return user;
    }

    [TestMethod]
    public void Should_ReturnEntriesOfFilter_When_QueryIsValid()
    {
        var tournamentId = Guid.NewGuid();
        var actor = CreateActor();
        var entry = AuditEntry.Create(AuditedEntity.Tournament, tournamentId, "Tournament resumed.", actor,
            new DateTime(2026, 10, 23, 9, 0, 0, DateTimeKind.Utc));
        _auditRepository.Setup(repository => repository.GetAll(It.Is<AuditFilter>(filter =>
                filter.Entity == AuditedEntity.Tournament && filter.EntityId == tournamentId
                && filter.From == From && filter.To == To)))
            .Returns([entry]);

        var (entries, notification) = CreateService().GetEntries(
            new GetAuditLogsQuery("Tournament", tournamentId, From, To));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(entries);
        var response = entries.Single();
        Assert.AreEqual(entry.Id, response.Id);
        Assert.AreEqual(entry.OccurredAt, response.OccurredAt);
        Assert.AreEqual("Tournament", response.Entity);
        Assert.AreEqual(tournamentId, response.EntityId);
        Assert.AreEqual("Tournament resumed.", response.Description);
        Assert.AreEqual(actor.Id, response.UserId);
        Assert.AreEqual("anag", response.UserNickname);
        _auditRepository.VerifyAll();
    }

    [TestMethod]
    [DataRow(null, "La entidad es obligatoria.")]
    [DataRow("  ", "La entidad es obligatoria.")]
    [DataRow("Battle", "La entidad debe ser Skill o Tournament.")]
    public void Should_RejectWithoutQuerying_When_EntityIsMissingOrUnknown(string? entity, string expected)
    {
        var (entries, notification) = CreateService().GetEntries(
            new GetAuditLogsQuery(entity, Guid.NewGuid(), From, To));

        Assert.IsNull(entries);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors.Single().Kind);
        Assert.AreEqual(expected, notification.Errors.Single().Message);
        _auditRepository.Verify(repository => repository.GetAll(It.IsAny<AuditFilter>()), Times.Never);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Should_RejectWithoutQuerying_When_EntityIdIsMissingOrEmpty(bool isEmpty)
    {
        Guid? entityId = isEmpty ? Guid.Empty : null;

        var (entries, notification) = CreateService().GetEntries(
            new GetAuditLogsQuery("Tournament", entityId, From, To));

        Assert.IsNull(entries);
        Assert.AreEqual("El id de la entidad es obligatorio.", notification.Errors.Single().Message);
        _auditRepository.Verify(repository => repository.GetAll(It.IsAny<AuditFilter>()), Times.Never);
    }

    [TestMethod]
    public void Should_RejectWithoutQuerying_When_DateRangeIsMissing()
    {
        var (entries, notification) = CreateService().GetEntries(
            new GetAuditLogsQuery("Tournament", Guid.NewGuid(), null, null));

        Assert.IsNull(entries);
        CollectionAssert.AreEqual(new[] { "La fecha y hora desde es obligatoria.", "La fecha y hora hasta es obligatoria." },
            notification.Errors.Select(error => error.Message).ToArray());
        _auditRepository.Verify(repository => repository.GetAll(It.IsAny<AuditFilter>()), Times.Never);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    public void Should_RejectWithoutQuerying_When_FromIsNotEarlierThanTo(int minutesAfterTo)
    {
        var (entries, notification) = CreateService().GetEntries(
            new GetAuditLogsQuery("Tournament", Guid.NewGuid(), To.AddMinutes(minutesAfterTo), To));

        Assert.IsNull(entries);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors.Single().Kind);
        Assert.AreEqual("La fecha y hora desde debe ser anterior a la fecha y hora hasta.", notification.Errors.Single().Message);
        _auditRepository.Verify(repository => repository.GetAll(It.IsAny<AuditFilter>()), Times.Never);
    }
}
