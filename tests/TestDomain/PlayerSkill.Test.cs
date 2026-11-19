using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;

namespace TestDomain;

[TestClass]

public class PlayerSkillTest
{
    [TestMethod]
    public void Should_AssignProvidedValues_When_PlayerSkillIsCreated()
    {
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(player);
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Sample skill description", "Meme", 3);
        Assert.IsNotNull(skill);
        var declaredAt = new DateOnly(2026, 9, 12);

        var (playerSkill, notification) = PlayerSkill.Create(player, skill, 4, declaredAt);

        Assert.IsFalse(notification.HasErrors);
        Assert.IsNotNull(playerSkill);
        Assert.AreEqual(player.Id, playerSkill.PlayerId);
        Assert.AreEqual(skill.Id, playerSkill.SkillId);
        Assert.AreEqual(player, playerSkill.Player);
        Assert.AreEqual(skill, playerSkill.Skill);
        Assert.AreEqual(4, playerSkill.MasteryLevel);
        Assert.AreEqual(declaredAt, playerSkill.DeclaredAt);
    }

    [TestMethod]
    public void Should_CreateInstanceWithDefaultValues_When_PrivateConstructorIsInvokedByEfCore()
    {
        var playerSkill = (PlayerSkill)Activator.CreateInstance(typeof(PlayerSkill), nonPublic: true)!;

        Assert.IsNull(playerSkill.Player);
        Assert.AreEqual(0, playerSkill.MasteryLevel);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(6)]
    public void Should_ReturnValidationError_When_MasteryLevelIsOutsideRange(int masteryLevel)
    {
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(player);
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Sample skill description", "Meme", 3);
        Assert.IsNotNull(skill);

        var (declaration, notification) = PlayerSkill.Create(player, skill, masteryLevel, new DateOnly(2026, 9, 29));

        Assert.IsNull(declaration);
        Assert.IsTrue(notification.HasErrors);
        Assert.AreEqual(NotificationErrorKind.Validation, notification.Errors[0].Kind);
    }

    [TestMethod]
    public void Should_ReturnConflict_When_SkillIsInactive()
    {
        var (player, _) = User.Create("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        Assert.IsNotNull(player);
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Sample skill description", "Meme", 3);
        Assert.IsNotNull(skill);
        skill.Deactivate();

        var (declaration, notification) = PlayerSkill.Create(player, skill, 4, new DateOnly(2026, 9, 29));

        Assert.IsNull(declaration);
        Assert.AreEqual(NotificationErrorKind.Conflict, notification.Errors[0].Kind);
        StringAssert.Contains(notification.Errors[0].Message, "inactiva");
    }
}
