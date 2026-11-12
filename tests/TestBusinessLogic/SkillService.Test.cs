using BusinessLogic;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using IDataAccess;
using Models;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class SkillServiceTests
{
    private readonly Mock<ISkillRepository> _skillRepository = new();
    private readonly Mock<IAuditTrail> _auditTrail = new(MockBehavior.Strict);

    private static CreateSkillRequest ValidRequest()
    {
        return new CreateSkillRequest("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
    }

    private SkillService CreateService()
    {
        return new SkillService(_skillRepository.Object, _auditTrail.Object);
    }

    [TestMethod]
    public void Should_AddActiveSkillAndReturnIt_When_DataIsValid()
    {
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Skill, It.IsAny<Guid>(), "Skill created.",
            It.IsAny<Guid>()));
        var service = CreateService();

        var (skill, notification) = service.CreateSkill(Guid.NewGuid(), ValidRequest());

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(skill);
        Assert.AreEqual("SIXSEVEN", skill.Code);
        Assert.AreEqual("Six-Seven", skill.Name);
        Assert.AreEqual("Skill de ejemplo con descripcion suficiente", skill.Description);
        Assert.AreEqual("Meme", skill.Category);
        Assert.AreEqual(3, skill.Difficulty);
        Assert.IsTrue(skill.IsActive);
        _skillRepository.Verify(r => r.Add(skill), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnErrorAndNotSave_When_CodeIsAlreadyRegistered()
    {
        _skillRepository.Setup(r => r.ExistsByCode("SIXSEVEN")).Returns(true);
        var service = CreateService();

        var (skill, notification) = service.CreateSkill(Guid.NewGuid(), ValidRequest());

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "El código ya está registrado." }, notification.Errors.Select(error => error.Message).ToArray());
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _skillRepository.Verify(r => r.Add(It.IsAny<Skill>()), Times.Never);
    }

    [TestMethod]
    public void Should_NotAddSkill_When_SkillDataIsInvalid()
    {
        var request = new CreateSkillRequest("AB", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        var service = CreateService();

        var (skill, notification) = service.CreateSkill(Guid.NewGuid(), request);

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "El código debe tener entre 5 y 20 caracteres." },
            notification.Errors.Select(error => error.Message).ToArray());
        _skillRepository.Verify(r => r.Add(It.IsAny<Skill>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnRepositorySkills_When_GettingSkillsWithFilters()
    {
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        _skillRepository.Setup(r => r.GetAll(It.IsAny<SkillFilter>()))
            .Returns([skill]);
        var service = CreateService();

        var skills = service.GetSkills(new GetSkillsQuery("six", "Meme", 3, true));

        CollectionAssert.AreEqual(new[] { skill }, skills.ToArray());
        _skillRepository.Verify(r => r.GetAll(It.Is<SkillFilter>(f =>
            f.Name == "six" && f.Category == "Meme" && f.Difficulty == 3 && f.IsActive == true)), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnRepositorySkill_When_GettingSkillById()
    {
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        _skillRepository.Setup(r => r.GetById(skill.Id)).Returns(skill);
        var service = CreateService();

        var (found, notification) = service.GetSkill(skill.Id);

        Assert.AreEqual(skill, found);
        Assert.IsFalse(notification.HasErrors);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_GettingSkillThatDoesNotExist()
    {
        var service = CreateService();

        var (found, notification) = service.GetSkill(Guid.NewGuid());

        Assert.IsNull(found);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
    }

    private static Skill ExistingSkill(bool active = true)
    {
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        if(!active)
        {
            skill.Deactivate();
        }

        return skill;
    }

    private static UpdateSkillRequest ValidUpdateRequest(bool isActive = true)
    {
        return new UpdateSkillRequest("Six-Seven 2", "Descripcion actualizada de la skill", "Dance", 4, isActive);
    }

    [TestMethod]
    public void Should_UpdateSkillAndPersist_When_DataIsValid()
    {
        var existing = ExistingSkill();
        _skillRepository.Setup(r => r.GetById(existing.Id)).Returns(existing);
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Skill, existing.Id, "Skill updated.", It.IsAny<Guid>()));
        var service = CreateService();

        var (skill, notification) = service.UpdateSkill(Guid.NewGuid(), existing.Id, ValidUpdateRequest());

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(skill);
        Assert.AreEqual("SIXSEVEN", skill.Code);
        Assert.AreEqual("Six-Seven 2", skill.Name);
        Assert.AreEqual("Descripcion actualizada de la skill", skill.Description);
        Assert.AreEqual("Dance", skill.Category);
        Assert.AreEqual(4, skill.Difficulty);
        _skillRepository.Verify(r => r.Update(existing), Times.Once);
    }

    [TestMethod]
    public void Should_ReturnNotFound_When_SkillToUpdateDoesNotExist()
    {
        _skillRepository.Setup(r => r.GetById(It.IsAny<Guid>())).Returns((Skill?)null);
        var service = CreateService();

        var (skill, notification) = service.UpdateSkill(Guid.NewGuid(), Guid.NewGuid(), ValidUpdateRequest());

        Assert.IsNull(skill);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        _skillRepository.Verify(r => r.Update(It.IsAny<Skill>()), Times.Never);
    }

    [TestMethod]
    public void Should_ReturnErrorsAndNotPersist_When_UpdateDataIsInvalid()
    {
        var existing = ExistingSkill();
        _skillRepository.Setup(r => r.GetById(existing.Id)).Returns(existing);
        var request = new UpdateSkillRequest("Ab", "Descripcion actualizada de la skill", "Dance", 4, true);
        var service = CreateService();

        var (skill, notification) = service.UpdateSkill(Guid.NewGuid(), existing.Id, request);

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "El nombre debe tener entre 3 y 40 caracteres." },
            notification.Errors.Select(error => error.Message).ToArray());
        _skillRepository.Verify(r => r.Update(It.IsAny<Skill>()), Times.Never);
    }

    [TestMethod]
    public void Should_DeactivateSkill_When_IsActiveIsFalse()
    {
        var existing = ExistingSkill();
        _skillRepository.Setup(r => r.GetById(existing.Id)).Returns(existing);
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Skill, existing.Id, It.IsAny<string>(),
            It.IsAny<Guid>()));
        var service = CreateService();

        var (skill, _) = service.UpdateSkill(Guid.NewGuid(), existing.Id, ValidUpdateRequest(false));

        Assert.IsNotNull(skill);
        Assert.IsFalse(skill.IsActive);
        _skillRepository.Verify(r => r.Update(existing), Times.Once);
    }

    [TestMethod]
    public void Should_ReactivateSkill_When_IsActiveIsTrue()
    {
        var existing = ExistingSkill(active: false);
        _skillRepository.Setup(r => r.GetById(existing.Id)).Returns(existing);
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Skill, existing.Id, It.IsAny<string>(),
            It.IsAny<Guid>()));
        var service = CreateService();

        var (skill, _) = service.UpdateSkill(Guid.NewGuid(), existing.Id, ValidUpdateRequest(true));

        Assert.IsNotNull(skill);
        Assert.IsTrue(skill.IsActive);
    }

    [TestMethod]
    public void Should_RecordCreationByActorBeforeSaving_When_SkillIsCreated()
    {
        var actorId = Guid.NewGuid();
        var calls = new List<string>();
        Guid? recordedId = null;
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Skill, It.IsAny<Guid>(), "Skill created.", actorId))
            .Callback<AuditedEntity, Guid, string, Guid>((_, id, _, _) =>
            {
                recordedId = id;
                calls.Add("record");
            });
        _skillRepository.Setup(repository => repository.Add(It.IsAny<Skill>())).Callback(() => calls.Add("save"));

        var (skill, notification) = CreateService().CreateSkill(actorId, ValidRequest());

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(skill);
        Assert.AreEqual(skill.Id, recordedId);
        CollectionAssert.AreEqual(new[] { "record", "save" }, calls);
        _auditTrail.VerifyAll();
    }

    [TestMethod]
    [DataRow(true, true, "Skill updated.")]
    [DataRow(true, false, "Skill updated and deactivated.")]
    [DataRow(false, true, "Skill updated and activated.")]
    public void Should_RecordUpdateByActorBeforeSaving_When_SkillIsUpdated(bool wasActive, bool isActive,
        string expected)
    {
        var actorId = Guid.NewGuid();
        var existing = ExistingSkill(wasActive);
        var calls = new List<string>();
        _skillRepository.Setup(r => r.GetById(existing.Id)).Returns(existing);
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Skill, existing.Id, expected, actorId))
            .Callback(() => calls.Add("record"));
        _skillRepository.Setup(r => r.Update(existing)).Callback(() => calls.Add("save"));

        var (skill, notification) = CreateService().UpdateSkill(actorId, existing.Id, ValidUpdateRequest(isActive));

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(skill);
        CollectionAssert.AreEqual(new[] { "record", "save" }, calls);
        _auditTrail.VerifyAll();
    }

    [TestMethod]
    public void Should_RecordImporterAndActorBeforeSaving_When_ImportedSkillIsCreated()
    {
        var actorId = Guid.NewGuid();
        var calls = new List<string>();
        _auditTrail.Setup(audit => audit.Record(AuditedEntity.Skill, It.IsAny<Guid>(),
                "Skill created by importer 'xml'.", actorId))
            .Callback(() => calls.Add("record"));
        _skillRepository.Setup(repository => repository.Add(It.IsAny<Skill>())).Callback(() => calls.Add("save"));

        var (skill, notification) = CreateService().CreateImportedSkill(actorId, ValidRequest(), "xml");

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(skill);
        Assert.IsTrue(skill.IsActive);
        CollectionAssert.AreEqual(new[] { "record", "save" }, calls);
        _auditTrail.VerifyAll();
    }
}
