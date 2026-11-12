using Domain.Entities;
using Domain.Shared.Validation;
namespace TestDomain;

[TestClass]
public class SkillTests
{
    private static (Skill? Skill, Notification Notification) CreateWith(
        string code = "SIXSEVEN",
        string name = "Six-Seven",
        string description = "Skill de ejemplo con descripcion suficiente",
        string category = "Meme",
        int difficulty = 3)
    {
        return Skill.Create(code, name, description, category, difficulty);
    }

    [TestMethod]
    public void Should_CreateSkillAsActive_When_SkillIsCreated()
    {
        var (skill, _) = CreateWith(description: "Descripcion de la skill de ejemplo");

        Assert.IsNotNull(skill);
        Assert.IsTrue(skill.IsActive);
    }

    [TestMethod]
    public void Should_CreateInstanceWithDefaultValues_When_PrivateConstructorIsInvokedByEfCore()
    {
        var skill = (Skill)Activator.CreateInstance(typeof(Skill), nonPublic: true)!;

        Assert.AreEqual(string.Empty, skill.Code);
        Assert.IsFalse(skill.IsActive);
    }

    [TestMethod]
    public void Should_GenerateDifferentIds_When_TwoSkillsAreCreated()
    {
        var (skill1, _) = CreateWith("SIXSEVEN", "Six-Seven", "description of the skill", "Meme", 3);
        var (skill2, _) = CreateWith("DANCE", "Dance", "Description of the skill", "Meme", 5);

        Assert.IsNotNull(skill1);
        Assert.IsNotNull(skill2);
        Assert.AreNotEqual(skill1.Id, skill2.Id);
    }

    [TestMethod]
    public void Should_ReturnActiveSkillWithProvidedValues_When_DataIsValid()
    {
        var (skill, notification) = CreateWith();

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(skill);
        Assert.AreEqual("SIXSEVEN", skill.Code);
        Assert.AreEqual("Six-Seven", skill.Name);
        Assert.AreEqual("Skill de ejemplo con descripcion suficiente", skill.Description);
        Assert.AreEqual("Meme", skill.Category);
        Assert.AreEqual(3, skill.Difficulty);
        Assert.IsTrue(skill.IsActive);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void Should_ReturnNullSkillAndError_When_CodeIsNullOrEmpty(string code)
    {
        var (skill, notification) = CreateWith(code: code);

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "El código no puede ser nulo ni vacío." }, notification.Errors.Select(error => error.Message).ToArray());
    }

    [TestMethod]
    [DataRow("ABCD")]
    [DataRow("ABCDEFGHIJKLMNOPQRSTU")]
    public void Should_ReturnNullSkillAndError_When_CodeLengthIsOutOfRange(string code)
    {
        var (skill, notification) = CreateWith(code: code);

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "El código debe tener entre 5 y 20 caracteres." },
            notification.Errors.Select(error => error.Message).ToArray());
    }

    [TestMethod]
    [DataRow("ABC-123")]
    [DataRow("ABC 123")]
    public void Should_ReturnNullSkillAndError_When_CodeIsNotAlphanumeric(string code)
    {
        var (skill, notification) = CreateWith(code: code);

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "El código debe ser alfanumérico y no puede contener espacios." },
            notification.Errors.Select(error => error.Message).ToArray());
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void Should_ReturnNullSkillAndError_When_NameIsNullOrEmpty(string name)
    {
        var (skill, notification) = CreateWith(name: name);

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "El nombre no puede ser nulo ni vacío." }, notification.Errors.Select(error => error.Message).ToArray());
    }

    [TestMethod]
    [DataRow("Ab")]
    [DataRow("Nombre de skill demasiado largo para ser valido")]
    public void Should_ReturnNullSkillAndError_When_NameLengthIsOutOfRange(string name)
    {
        var (skill, notification) = CreateWith(name: name);

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "El nombre debe tener entre 3 y 40 caracteres." },
            notification.Errors.Select(error => error.Message).ToArray());
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void Should_ReturnNullSkillAndError_When_DescriptionIsNullOrEmpty(string description)
    {
        var (skill, notification) = CreateWith(description: description);

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "La descripción no puede ser nula ni vacía." }, notification.Errors.Select(error => error.Message).ToArray());
    }

    [TestMethod]
    [DataRow(19)]
    [DataRow(301)]
    public void Should_ReturnNullSkillAndError_When_DescriptionLengthIsOutOfRange(int length)
    {
        var (skill, notification) = CreateWith(description: new string('a', length));

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "La descripción debe tener entre 20 y 300 caracteres." },
            notification.Errors.Select(error => error.Message).ToArray());
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void Should_ReturnNullSkillAndError_When_CategoryIsNullOrEmpty(string category)
    {
        var (skill, notification) = CreateWith(category: category);

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "La categoría no puede ser nula ni vacía." }, notification.Errors.Select(error => error.Message).ToArray());
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(0)]
    [DataRow(6)]
    public void Should_ReturnNullSkillAndError_When_DifficultyIsOutOfRange(int difficulty)
    {
        var (skill, notification) = CreateWith(difficulty: difficulty);

        Assert.IsNull(skill);
        CollectionAssert.AreEqual(new[] { "La dificultad debe estar entre 1 y 5." }, notification.Errors.Select(error => error.Message).ToArray());
    }

    [TestMethod]
    public void Should_ReturnSkill_When_ValuesAreExactlyAtTheLimits()
    {
        var (minimum, minimumNotification) = CreateWith(new string('A', 5), new string('n', 3),
            new string('d', 20), "C", 1);
        var (maximum, maximumNotification) = CreateWith(new string('A', 20), new string('n', 40),
            new string('d', 300), "C", 5);

        Assert.IsFalse(minimumNotification.HasErrors);
        Assert.IsNotNull(minimum);
        Assert.IsFalse(maximumNotification.HasErrors);
        Assert.IsNotNull(maximum);
    }

    [TestMethod]
    public void Should_ReturnAllErrors_When_SeveralFieldsAreInvalid()
    {
        var (skill, notification) = CreateWith("AB", "Ab", "corta", string.Empty, 9);

        Assert.IsNull(skill);
        Assert.HasCount(5, notification.Errors);
    }

    [TestMethod]
    public void Should_UpdateFieldsAndKeepIdAndCode_When_UpdateDataIsValid()
    {
        var (skill, _) = CreateWith();
        Assert.IsNotNull(skill);
        var id = skill.Id;

        var notification = skill.Update("Six-Seven 2", "Descripcion actualizada de la skill", "Dance", 4, false);

        Assert.IsFalse(notification.HasErrors);
        Assert.AreEqual(id, skill.Id);
        Assert.AreEqual("SIXSEVEN", skill.Code);
        Assert.AreEqual("Six-Seven 2", skill.Name);
        Assert.AreEqual("Descripcion actualizada de la skill", skill.Description);
        Assert.AreEqual("Dance", skill.Category);
        Assert.AreEqual(4, skill.Difficulty);
        Assert.IsFalse(skill.IsActive);
    }

    [TestMethod]
    public void Should_NotChangeSkillAndReportAllErrors_When_UpdateDataIsInvalid()
    {
        var (skill, _) = CreateWith();
        Assert.IsNotNull(skill);

        var notification = skill.Update("Ab", "corta", " ", 9, false);

        Assert.HasCount(4, notification.Errors);
        Assert.AreEqual("Six-Seven", skill.Name);
        Assert.AreEqual("Skill de ejemplo con descripcion suficiente", skill.Description);
        Assert.AreEqual("Meme", skill.Category);
        Assert.AreEqual(3, skill.Difficulty);
        Assert.IsTrue(skill.IsActive);
    }

    [TestMethod]
    public void Should_BeInactive_When_SkillIsDeactivated()
    {
        var (skill, _) = CreateWith();
        Assert.IsNotNull(skill);

        skill.Deactivate();

        Assert.IsFalse(skill.IsActive);
    }

    [TestMethod]
    public void Should_BeActive_When_InactiveSkillIsActivated()
    {
        var (skill, _) = CreateWith();
        Assert.IsNotNull(skill);
        skill.Deactivate();

        skill.Activate();

        Assert.IsTrue(skill.IsActive);
    }
}
