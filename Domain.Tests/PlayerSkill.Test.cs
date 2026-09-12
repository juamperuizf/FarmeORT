using Domain.Entities;
using Domain.Enums;

namespace Domain.Tests;
[TestClass]
public class PlayerSkill_Test
{
    [TestMethod]
    public void Should_AssignProvidedValues_When_DeclaredSkillIsCreated()
    {
        var player = new User("Bruno", "Perez", "bruno@mail.com", "brunop",
            "hashedPassword", new DateOnly(2005, 3, 15), Role.Player);
        var skill = new Skill("SIXSEVEN", "Six-Seven", "Sample skill description", "Meme", 3);
        var declaredAt = new DateOnly(2026, 9, 12);

        var declaredSkill = new DeclaredSkill(player, skill, 4, declaredAt);

        Assert.AreEqual(player, declaredSkill.Player);
        Assert.AreEqual(skill, declaredSkill.Skill);
        Assert.AreEqual(4, declaredSkill.MasteryLevel);
        Assert.AreEqual(declaredAt, declaredSkill.DeclaredAt);
    }
}
