using DataAccess.Randomization;
using Domain.Entities;
using Domain.Enums;
using Moq;

namespace TestDataAccess;

[TestClass]
public class RandomPlayerSelectorTests
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    public void Should_SelectEitherPlayer_When_RandomIndexIsGenerated(int index)
    {
        var first = CreatePlayer("first");
        var second = CreatePlayer("second");
        var random = new Mock<Random>(MockBehavior.Strict);
        random.Setup(generator => generator.Next(2)).Returns(index);
        var selector = new RandomPlayerSelector(random.Object);

        var selected = selector.Select(first, second);

        Assert.AreSame(index == 0 ? first : second, selected);
        random.VerifyAll();
    }

    private static User CreatePlayer(string nickname)
    {
        var (player, _) = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname,
            "hashed-value", new DateOnly(1990, 1, 1), Role.Player);
        Assert.IsNotNull(player);
        return player;
    }
}
