using Domain.Entities;
namespace Domain.Tests;

[TestClass]
public class SkillTests
{
    [TestMethod]
    public void Should_CreateSkillAsActive_When_SkillIsCreated()
    {
        var skill = new Skill("SIXSEVEN", "Six-Seven", "Descripcion de la skill de ejemplo", "Meme", 3);

        Assert.IsTrue(skill.IsActive);
    }

    [TestMethod]
    public void Should_CreateInstanceWithDefaultValues_When_PrivateConstructorIsInvokedByEfCore()
    {
        var skill = (Skill)Activator.CreateInstance(typeof(Skill), nonPublic: true)!;

        Assert.AreEqual(string.Empty, skill.Code);
        Assert.IsFalse(skill.IsActive);
    }
}

/*
    [TestMethod]
    public void Should_GenerateDifferentIds_When_TwoSkillsAreCreated()
    {
        var skill1 = new Skill("SIXSEVEN", "Six-Seven", "description of the skill", "Meme", 3);
        var skill2 = new Skill("DANCE", "Dance", "Description of the skill", "Meme", 5);

        Assert.AreNotEqual(skill1.Id, skill2.Id);
    }
    */
