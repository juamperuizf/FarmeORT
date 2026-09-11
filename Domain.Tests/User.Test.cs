using Domain.Entities;
namespace Domain.Tests;

[TestClass]
public class UserTests
{
    [TestMethod]
    public void Should_Instantiate_User_Successfully()
    {
        var user = new User();
        Assert.IsNotNull(user);
    }
}
