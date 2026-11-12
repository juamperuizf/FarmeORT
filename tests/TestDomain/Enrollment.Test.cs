using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;

namespace TestDomain;

[TestClass]
public class EnrollmentTest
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
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, CreateUser(Role.Organizer), EloRule.StandardId);
        Assert.IsNotNull(tournament);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(tournament, status);
        return tournament;
    }

    private static Enrollment CreateEnrollment()
    {
        return Enrollment.Create(CreateUser(Role.Player), CreateTournament(), DateTime.UtcNow, false, 0, []).Enrollment!;
    }

    [TestMethod]
    public void Should_GenerateDifferentIds_When_TwoEnrollmentsAreCreated()
    {
        var player = CreateUser(Role.Player);
        var tournament = CreateTournament();

        var enrollment1 = Enrollment.Create(player, tournament, new DateTime(2026, 9, 12, 14, 30, 0), false, 0, []).Enrollment!;
        var enrollment2 = Enrollment.Create(player, tournament, new DateTime(2026, 9, 12, 14, 31, 0), false, 0, []).Enrollment!;

        Assert.AreNotEqual(enrollment1.Id, enrollment2.Id);
    }

    [TestMethod]
    public void Should_CreateEnrollmentAsAccepted_When_EnrollmentIsCreated()
    {
        var player = CreateUser(Role.Player);
        var tournament = CreateTournament();
        var registeredAt = new DateTime(2026, 9, 12, 14, 30, 0);

        var enrollment = Enrollment.Create(player, tournament, registeredAt, false, 0, []).Enrollment!;

        Assert.AreEqual(EnrollmentStatus.Accepted, enrollment.Status);
    }

    [TestMethod]
    public void Should_RecordEnrollmentInTournament_When_RegistrationSucceeds()
    {
        var tournament = CreateTournament();

        var (enrollment, notification) = Enrollment.Create(CreateUser(Role.Player), tournament,
            DateTime.UtcNow, false, 0, []);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(enrollment);
        Assert.AreSame(tournament, enrollment.Tournament);
        Assert.AreEqual(1, tournament.Enrollments.Count);
        Assert.AreSame(enrollment, tournament.Enrollments[0]);
    }

    [TestMethod]
    public void Should_CreateInstanceWithDefaultValues_When_PrivateConstructorIsInvokedByEfCore()
    {
        var enrollment = (Enrollment)Activator.CreateInstance(typeof(Enrollment), nonPublic: true)!;

        Assert.AreEqual(Guid.Empty, enrollment.Id);
        Assert.IsNull(enrollment.Player);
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
    public void Should_EliminateAcceptedEnrollment_When_PlayerLosesBattle()
    {
        var enrollment = CreateEnrollment();
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(enrollment.Tournament,
            TournamentStatus.InProgress);

        var notification = enrollment.Eliminate();

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(EnrollmentStatus.Eliminated, enrollment.Status);
    }

    [TestMethod]
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.Open)]
    [DataRow(EnrollmentStatus.Cancelled, TournamentStatus.InProgress)]
    [DataRow(EnrollmentStatus.Eliminated, TournamentStatus.InProgress)]
    public void Should_RejectElimination_When_EnrollmentCannotLoseBattle(EnrollmentStatus status,
        TournamentStatus tournamentStatus)
    {
        var enrollment = CreateEnrollment();
        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(enrollment, status);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(enrollment.Tournament,
            tournamentStatus);

        var notification = enrollment.Eliminate();

        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(status, enrollment.Status);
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

    [TestMethod]
    [DataRow(TournamentStatus.Open, true)]
    [DataRow(TournamentStatus.Open, false)]
    [DataRow(TournamentStatus.InProgress, true)]
    [DataRow(TournamentStatus.InProgress, false)]
    public void Should_RejectSkillRemoval_When_AcceptedEnrollmentRequiresSkillInActiveTournament(
        TournamentStatus tournamentStatus, bool isSkillActive)
    {
        var enrollment = CreateEnrollment();
        var (skill, _) = Skill.Create("SKILL1", "Skill Uno", "Sample skill description", "Meme", 3);
        Assert.IsNotNull(skill);
        Assert.IsFalse(enrollment.Tournament.AddRequiredSkill(skill, []).HasErrors);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(enrollment.Tournament, tournamentStatus);
        if(!isSkillActive)
        {
            skill.Deactivate();
        }

        var notification = enrollment.ValidateSkillRemoval(skill.Id);

        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(EnrollmentStatus.Accepted, enrollment.Status);
        Assert.AreEqual(tournamentStatus, enrollment.Tournament.Status);
    }

    [TestMethod]
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.Open, false)]
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.InProgress, false)]
    [DataRow(EnrollmentStatus.Cancelled, TournamentStatus.Open, true)]
    [DataRow(EnrollmentStatus.Cancelled, TournamentStatus.InProgress, true)]
    [DataRow(EnrollmentStatus.Eliminated, TournamentStatus.Open, true)]
    [DataRow(EnrollmentStatus.Eliminated, TournamentStatus.InProgress, true)]
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.Finished, true)]
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.Cancelled, true)]
    public void Should_AllowSkillRemoval_When_EnrollmentDoesNotRequireKeepingTheSkill(EnrollmentStatus status,
        TournamentStatus tournamentStatus, bool isRequired)
    {
        var enrollment = CreateEnrollment();
        var (skill, _) = Skill.Create("SKILL1", "Skill Uno", "Sample skill description", "Meme", 3);
        Assert.IsNotNull(skill);
        if(isRequired)
        {
            Assert.IsFalse(enrollment.Tournament.AddRequiredSkill(skill, []).HasErrors);
        }

        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(enrollment, status);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(enrollment.Tournament, tournamentStatus);

        var notification = enrollment.ValidateSkillRemoval(skill.Id);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(status, enrollment.Status);
        Assert.AreEqual(tournamentStatus, enrollment.Tournament.Status);
    }

    [TestMethod]
    public void Should_AllowSkillRemoval_When_TournamentRequiresAnotherSkill()
    {
        var enrollment = CreateEnrollment();
        var (requiredSkill, _) = Skill.Create("SKILL1", "Skill Uno", "Sample skill description", "Meme", 3);
        Assert.IsNotNull(requiredSkill);
        Assert.IsFalse(enrollment.Tournament.AddRequiredSkill(requiredSkill, []).HasErrors);

        var notification = enrollment.ValidateSkillRemoval(Guid.NewGuid());

        Assert.IsFalse(notification.HasErrors);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Open)]
    [DataRow(TournamentStatus.InProgress)]
    public void Should_ReportActiveCommitment_When_EnrollmentIsAcceptedInActiveTournament(TournamentStatus tournamentStatus)
    {
        var enrollment = CreateEnrollment();
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(enrollment.Tournament, tournamentStatus);

        var notification = enrollment.ValidateActiveCommitment();

        Assert.AreEqual(Domain.Shared.Validation.NotificationErrorKind.Conflict, notification.Errors.Single().Kind);
        Assert.AreEqual(EnrollmentStatus.Accepted, enrollment.Status);
    }

    [TestMethod]
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.Finished)]
    [DataRow(EnrollmentStatus.Accepted, TournamentStatus.Cancelled)]
    [DataRow(EnrollmentStatus.Eliminated, TournamentStatus.Open)]
    [DataRow(EnrollmentStatus.Eliminated, TournamentStatus.InProgress)]
    [DataRow(EnrollmentStatus.Cancelled, TournamentStatus.Open)]
    [DataRow(EnrollmentStatus.Cancelled, TournamentStatus.InProgress)]
    public void Should_ReportNoCommitment_When_EnrollmentIsResolvedOrTournamentIsClosed(EnrollmentStatus status,
        TournamentStatus tournamentStatus)
    {
        var enrollment = CreateEnrollment();
        typeof(Enrollment).GetProperty(nameof(Enrollment.Status))!.SetValue(enrollment, status);
        typeof(Tournament).GetProperty(nameof(Tournament.Status))!.SetValue(enrollment.Tournament, tournamentStatus);

        var notification = enrollment.ValidateActiveCommitment();

        Assert.IsFalse(notification.HasErrors);
    }
}
