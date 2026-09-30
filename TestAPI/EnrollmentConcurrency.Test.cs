using System.Net;
using System.Net.Http.Headers;
using DataAccess.Security;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace TestAPI;

[TestClass]
[TestCategory("SqlServer")]
public class EnrollmentConcurrencyTests
{
    private static User CreateUser(int number, Role role = Role.Player)
    {
        var (user, _) = User.Create("Ana", "Gomez", $"user{number}@mail.com", $"user{number}", "hashed-value",
            new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        return user;
    }

    private static async Task<(Guid TournamentId, Guid FirstPlayerId, Guid SecondPlayerId)> SeedAsync(
        SqlServerTestDatabase database, bool samePlayer)
    {
        var organizer = CreateUser(0, Role.Organizer);
        var players = Enumerable.Range(1, 5).Select(number => CreateUser(number)).ToArray();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer);
        Assert.IsNotNull(tournament);
        await using(var seed = database.CreateContext())
        {
            seed.Users.AddRange(players.Append(organizer));
            seed.Tournaments.Add(tournament);
            if(!samePlayer)
            {
                seed.Enrollments.AddRange(players.Take(3).Select(player =>
                    Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []).Enrollment!));
            }

            await seed.SaveChangesAsync();
        }

        return (tournament.Id, players[3].Id, players[samePlayer ? 3 : 4].Id);
    }

    private static HttpClient CreateClient(Uri address, Guid playerId)
    {
        var client = new HttpClient { BaseAddress = address };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(playerId, Role.Player));
        return client;
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Should_ReturnConflictAfterRetry_When_ConcurrentPlayersCompeteForEnrollment(bool samePlayer)
    {
        await using var database = await SqlServerTestDatabase.CreateAsync();
        var (tournamentId, firstPlayerId, secondPlayerId) = await SeedAsync(database, samePlayer);
        var barrier = new EnrollmentReadBarrier();
        await using var app = SqlServerTestApplication.Create(database, barrier);
        await app.StartAsync();
        var address = new Uri(app.Urls.Single());
        using var first = CreateClient(address, firstPlayerId);
        using var second = CreateClient(address, secondPlayerId);
        var path = $"/api/tournaments/{tournamentId}/enrollments";

        var responses = await Task.WhenAll(first.PostAsync(path, null), second.PostAsync(path, null));
        using var firstResult = responses[0];
        using var secondResult = responses[1];

        CollectionAssert.AreEquivalent(new[] { HttpStatusCode.Created, HttpStatusCode.Conflict },
            responses.Select(response => response.StatusCode).ToArray());
        Assert.IsGreaterThanOrEqualTo(3, barrier.Reads,
            "Both attempts read first; the deadlock victim must revalidate on retry.");
        await using var verify = database.CreateContext();
        Assert.AreEqual(samePlayer ? 1 : 4,
            await verify.Enrollments.CountAsync(enrollment => enrollment.Status == EnrollmentStatus.Accepted));
        Assert.IsFalse(await verify.Enrollments.GroupBy(enrollment => new
            {
                TournamentId = enrollment.Tournament.Id,
                PlayerId = enrollment.Player.Id,
            }).AnyAsync(group => group.Count() > 1));
    }
}
