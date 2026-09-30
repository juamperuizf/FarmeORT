using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DataAccess.Security;
using Domain.Entities;
using Domain.Enums;
using Models;

namespace TestAPI;

[TestClass]
[TestCategory("SqlServer")]
public class EnrollmentFlowTests
{
    private static User CreateUser(string nickname, Role role)
    {
        var (user, _) = User.Create("Ana", "Gomez", $"{nickname}@mail.com", nickname, "hashed-value",
            new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        return user;
    }

    private static async Task<(Guid PlayerId, Guid OtherPlayerId, Guid OrganizerId, Guid TournamentId)> SeedAsync(
        SqlServerTestDatabase database)
    {
        var player = CreateUser("player1", Role.Player);
        var otherPlayer = CreateUser("player2", Role.Player);
        var organizer = CreateUser("organizer1", Role.Organizer);
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizer);
        var (skill, _) = Skill.Create("SKILL1", "Skill Uno", "Sample skill description", "Meme", 3);
        Assert.IsNotNull(tournament);
        Assert.IsNotNull(skill);
        tournament.AddRequiredSkill(skill, []);
        var (declaration, _) = PlayerSkill.Create(player, skill, 1, DateOnly.FromDateTime(DateTime.Today));
        Assert.IsNotNull(declaration);
        await using var context = database.CreateContext();
        context.Users.AddRange(player, otherPlayer, organizer);
        context.Tournaments.Add(tournament);
        context.PlayerSkills.Add(declaration);
        await context.SaveChangesAsync();
        return (player.Id, otherPlayer.Id, organizer.Id, tournament.Id);
    }

    private static HttpClient CreateClient(Uri address, Guid actorId, Role role)
    {
        var client = new HttpClient { BaseAddress = address };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(actorId, role));
        return client;
    }

    private static async Task<EnrollmentResponse> PostAndReadAsync(HttpClient client, string path, HttpStatusCode expected)
    {
        using var result = await client.PostAsync(path, null);
        Assert.AreEqual(expected, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<EnrollmentResponse>();
        Assert.IsNotNull(response);
        return response;
    }

    private static async Task AssertQueryCountAsync(Uri address, Guid actorId, Role role, Guid tournamentId, int count)
    {
        using var client = CreateClient(address, actorId, role);
        var enrollments = await client.GetFromJsonAsync<List<EnrollmentResponse>>(
            $"/api/enrollments?tournamentId={tournamentId}");
        Assert.IsNotNull(enrollments);
        Assert.HasCount(count, enrollments);
    }

    [TestMethod]
    public async Task Should_PreserveHistoryAndRoleScope_When_PlayerCancelsAndEnrollsAgain()
    {
        await using var database = await SqlServerTestDatabase.CreateAsync();
        var (playerId, otherPlayerId, organizerId, tournamentId) = await SeedAsync(database);
        await using var app = SqlServerTestApplication.Create(database);
        await app.StartAsync();
        var address = new Uri(app.Urls.Single());
        using var player = CreateClient(address, playerId, Role.Player);
        using var otherPlayer = CreateClient(address, otherPlayerId, Role.Player);
        var path = $"/api/tournaments/{tournamentId}/enrollments";
        var first = await PostAndReadAsync(player, path, HttpStatusCode.Created);
        using var foreignCancellation = await otherPlayer.PostAsync($"/api/enrollments/{first.Id}/cancel", null);
        Assert.AreEqual(HttpStatusCode.Forbidden, foreignCancellation.StatusCode);
        using var missingSkill = await otherPlayer.PostAsync(path, null);
        Assert.AreEqual(HttpStatusCode.Conflict, missingSkill.StatusCode);

        var cancelled = await PostAndReadAsync(player, $"/api/enrollments/{first.Id}/cancel", HttpStatusCode.OK);
        var second = await PostAndReadAsync(player, path, HttpStatusCode.Created);

        Assert.AreEqual(first.Id, cancelled.Id);
        Assert.AreEqual(first.RegisteredAt, cancelled.RegisteredAt);
        Assert.AreEqual("Cancelled", cancelled.Status);
        Assert.AreNotEqual(first.Id, second.Id);
        Assert.AreEqual("Accepted", second.Status);
        var history = await player.GetFromJsonAsync<List<EnrollmentResponse>>(
            $"/api/enrollments?tournamentId={tournamentId}&status=Cancelled");
        Assert.IsNotNull(history);
        Assert.AreEqual(first.Id, history.Single().Id);
        await AssertQueryCountAsync(address, playerId, Role.Player, tournamentId, 2);
        await AssertQueryCountAsync(address, otherPlayerId, Role.Player, tournamentId, 0);
        await AssertQueryCountAsync(address, organizerId, Role.Organizer, tournamentId, 2);
        await AssertQueryCountAsync(address, Guid.NewGuid(), Role.Organizer, tournamentId, 0);
        await AssertQueryCountAsync(address, Guid.NewGuid(), Role.Administrator, tournamentId, 2);
    }
}
