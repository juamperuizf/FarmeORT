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
