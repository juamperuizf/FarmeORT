using BusinessLogic;
using Domain.Entities;
using Domain.Shared.Validation;
using IDataAccess;
using Models;
using Moq;

namespace TestBusinessLogic;

[TestClass]
public class SkillServiceTests
{
    private readonly Mock<ISkillRepository> _skillRepository = new();

    private static CreateSkillRequest ValidRequest()
    {
        return new CreateSkillRequest("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
    }

    private SkillService CreateService()
    {
        return new SkillService(_skillRepository.Object);
    }

    [TestMethod]
    public async Task Should_AddActiveSkillAndReturnIt_When_DataIsValid()
    {
        var service = CreateService();

        var (skill, notification) = await service.CreateSkill(ValidRequest());

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(skill);
        Assert.AreEqual("SIXSEVEN", skill.Code);
        Assert.AreEqual("Six-Seven", skill.Name);
        Assert.AreEqual("Skill de ejemplo con descripcion suficiente", skill.Description);
        Assert.AreEqual("Meme", skill.Category);
        Assert.AreEqual(3, skill.Difficulty);
        Assert.IsTrue(skill.IsActive);
        _skillRepository.Verify(r => r.AddAsync(skill), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnErrorAndNotSave_When_CodeIsAlreadyRegistered()
    {
        _skillRepository.Setup(r => r.ExistsByCodeAsync("SIXSEVEN")).ReturnsAsync(true);
        var service = CreateService();

        var (skill, notification) = await service.CreateSkill(ValidRequest());

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "Code is already registered." }, notification.Errors.Select(error => error.Message).ToArray());
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        _skillRepository.Verify(r => r.AddAsync(It.IsAny<Skill>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_NotAddSkill_When_SkillDataIsInvalid()
    {
        var request = new CreateSkillRequest("AB", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        var service = CreateService();

        var (skill, notification) = await service.CreateSkill(request);

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "Code needs to be between 5 and 20 characters." },
            notification.Errors.Select(error => error.Message).ToArray());
        _skillRepository.Verify(r => r.AddAsync(It.IsAny<Skill>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnRepositorySkills_When_GettingSkillsWithFilters()
    {
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        _skillRepository.Setup(r => r.GetAllAsync(It.IsAny<SkillFilter>()))
            .ReturnsAsync([skill]);
        var service = CreateService();

        var skills = await service.GetSkills(new GetSkillsQuery("six", "Meme", 3, true));

        CollectionAssert.AreEqual(new[] { skill }, skills.ToArray());
        _skillRepository.Verify(r => r.GetAllAsync(It.Is<SkillFilter>(f =>
            f.Name == "six" && f.Category == "Meme" && f.Difficulty == 3 && f.IsActive == true)), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnRepositorySkill_When_GettingSkillById()
    {
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        _skillRepository.Setup(r => r.GetByIdAsync(skill.Id)).ReturnsAsync(skill);
        var service = CreateService();

        var (found, notification) = await service.GetSkill(skill.Id);

        Assert.AreEqual(skill, found);
        Assert.IsFalse(notification.HasErrors);
    }

    [TestMethod]
    public async Task Should_ReturnNotFound_When_GettingSkillThatDoesNotExist()
    {
        var service = CreateService();

        var (found, notification) = await service.GetSkill(Guid.NewGuid());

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
    public async Task Should_UpdateSkillAndPersist_When_DataIsValid()
    {
        var existing = ExistingSkill();
        _skillRepository.Setup(r => r.GetByIdAsync(existing.Id)).ReturnsAsync(existing);
        var service = CreateService();

        var (skill, notification) = await service.UpdateSkill(existing.Id, ValidUpdateRequest());

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(skill);
        Assert.AreEqual("SIXSEVEN", skill.Code);
        Assert.AreEqual("Six-Seven 2", skill.Name);
        Assert.AreEqual("Descripcion actualizada de la skill", skill.Description);
        Assert.AreEqual("Dance", skill.Category);
        Assert.AreEqual(4, skill.Difficulty);
        _skillRepository.Verify(r => r.UpdateAsync(existing), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReturnNotFound_When_SkillToUpdateDoesNotExist()
    {
        _skillRepository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Skill?)null);
        var service = CreateService();

        var (skill, notification) = await service.UpdateSkill(Guid.NewGuid(), ValidUpdateRequest());

        Assert.IsNull(skill);
        Assert.AreEqual(NotificationErrorKind.NotFound, notification.Errors[0].Kind);
        _skillRepository.Verify(r => r.UpdateAsync(It.IsAny<Skill>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_ReturnErrorsAndNotPersist_When_UpdateDataIsInvalid()
    {
        var existing = ExistingSkill();
        _skillRepository.Setup(r => r.GetByIdAsync(existing.Id)).ReturnsAsync(existing);
        var request = new UpdateSkillRequest("Ab", "Descripcion actualizada de la skill", "Dance", 4, true);
        var service = CreateService();

        var (skill, notification) = await service.UpdateSkill(existing.Id, request);

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "Name needs to be between 3 and 40 characters." },
            notification.Errors.Select(error => error.Message).ToArray());
        _skillRepository.Verify(r => r.UpdateAsync(It.IsAny<Skill>()), Times.Never);
    }

    [TestMethod]
    public async Task Should_DeactivateSkill_When_IsActiveIsFalse()
    {
        var existing = ExistingSkill();
        _skillRepository.Setup(r => r.GetByIdAsync(existing.Id)).ReturnsAsync(existing);
        var service = CreateService();

        var (skill, _) = await service.UpdateSkill(existing.Id, ValidUpdateRequest(false));

        Assert.IsNotNull(skill);
        Assert.IsFalse(skill.IsActive);
        _skillRepository.Verify(r => r.UpdateAsync(existing), Times.Once);
    }

    [TestMethod]
    public async Task Should_ReactivateSkill_When_IsActiveIsTrue()
    {
        var existing = ExistingSkill(active: false);
        _skillRepository.Setup(r => r.GetByIdAsync(existing.Id)).ReturnsAsync(existing);
        var service = CreateService();

        var (skill, _) = await service.UpdateSkill(existing.Id, ValidUpdateRequest(true));

        Assert.IsNotNull(skill);
        Assert.IsTrue(skill.IsActive);
    }
}
