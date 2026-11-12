using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
using IDataAccess;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class AuditTrailTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 9, 21, 30, 0, TimeSpan.Zero);

    private readonly Mock<IAuditRepository> _auditRepository = new(MockBehavior.Strict);
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<TimeProvider> _clock = new(MockBehavior.Strict);

    private AuditTrail CreateTrail()
    {
        return new AuditTrail(_auditRepository.Object, _userRepository.Object, _clock.Object);
    }

    private static User CreateActor()
    {
        var (user, _) = User.Create("Ana", "Gomez", "ana@mail.com", "anag", "hashed-value",
            new DateOnly(1990, 1, 1), Role.Organizer);
        Assert.IsNotNull(user);
        return user;
    }

    [TestMethod]
    public void Should_StageEntryWithActorAndCurrentUtcTime_When_ChangeIsRecorded()
    {
        var actor = CreateActor();
        var tournamentId = Guid.NewGuid();
        AuditEntry? staged = null;
        _userRepository.Setup(repository => repository.GetById(actor.Id)).Returns(actor);
        _clock.Setup(clock => clock.GetUtcNow()).Returns(Now);
        _auditRepository.Setup(repository => repository.Stage(It.IsAny<AuditEntry>()))
            .Callback<AuditEntry>(entry => staged = entry);

        CreateTrail().Record(AuditedEntity.Tournament, tournamentId, "Tournament resumed.", actor.Id);

        Assert.IsNotNull(staged);
        Assert.AreNotEqual(Guid.Empty, staged.Id);
        Assert.AreEqual(AuditedEntity.Tournament, staged.Entity);
        Assert.AreEqual(tournamentId, staged.EntityId);
        Assert.AreEqual("Tournament resumed.", staged.Description);
        Assert.AreEqual(actor.Id, staged.UserId);
        Assert.AreEqual("anag", staged.UserNickname);
        Assert.AreEqual(Now.UtcDateTime, staged.OccurredAt);
        Assert.AreEqual(DateTimeKind.Utc, staged.OccurredAt.Kind);
        _auditRepository.VerifyAll();
        _userRepository.VerifyAll();
    }
}
