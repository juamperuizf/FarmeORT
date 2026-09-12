using Domain.Entities;
namespace Domain.Tests;

[TestClass]
public class SkillTests
{
    [TestMethod]
    public void Should_Instantiate_Skill_Successfully()
    {
        var skill = new Skill();
        Assert.IsNotNull(skill);
    }
}
