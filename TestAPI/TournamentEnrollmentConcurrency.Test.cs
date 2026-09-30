using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DataAccess.Security;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Models;

namespace TestAPI;

[TestClass]
[TestCategory("SqlServer")]
public class TournamentEnrollmentConcurrencyTests
{
    private static User CreateUser(int number, Role role = Role.Player)
    {
        var (user, _) = User.Create("Ana", "Gomez", $"user{number}@mail.com", $"user{number}", "hashed-value",
            new DateOnly(1990, 1, 1), role);
        Assert.IsNotNull(user);
        return user;
    }

    private static async Task<(Guid TournamentId, Guid OrganizerId, Guid PlayerId, Guid SkillId)> SeedAsync(
        SqlServerTestDatabase database, bool requiredSkill)
    {
        var organizer = CreateUser(0, Role.Organizer);
        var players = Enumerable.Range(1, 5).Select(number => CreateUser(number)).ToArray();
        var (tournament, _) = Tournament.Create("TORNEO1", "Copa FarmeORT", "Sample tournament description",
            DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), requiredSkill ? 4 : 8, organizer);
        var (skill, _) = Skill.Create("SKILL1", "Skill Uno", "Sample skill description", "Meme", 3);
        Assert.IsNotNull(tournament);
        Assert.IsNotNull(skill);
        await using var seed = database.CreateContext();
        seed.Users.AddRange(players.Append(organizer));
        seed.Tournaments.Add(tournament);
        seed.Skills.Add(skill);
        if(!requiredSkill)
        {
            seed.Enrollments.AddRange(players.Take(4).Select(player =>
                Enrollment.Create(player, tournament, DateTime.UtcNow, false, 0, []).Enrollment!));
        }

        await seed.SaveChangesAsync();
        return (tournament.Id, organizer.Id, players[4].Id, skill.Id);
    }

    private static HttpClient CreateClient(Uri address, Guid actorId, Role role)
    {
        var client = new HttpClient { BaseAddress = address };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(actorId, role));
        return client;
    }

    private static Task<HttpResponseMessage> ModifyAsync(HttpClient client, Guid tournamentId, Guid organizerId,
        Guid skillId, bool requiredSkill)
    {
        return requiredSkill
            ? client.PostAsJsonAsync($"/api/tournaments/{tournamentId}/required-skills", new RequiredSkillRequest(skillId))
            : client.PutAsJsonAsync($"/api/tournaments/{tournamentId}", new UpdateTournamentRequest("Copa FarmeORT",
                "Sample tournament description", DateTime.Now.AddDays(7), DateTime.Now.AddDays(21), 4, organizerId));
    }

    private static async Task AssertConsistentAsync(SqlServerTestDatabase database, bool requiredSkill)
    {
        await using var context = database.CreateContext();
        var tournament = await context.Tournaments.Include(item => item.RequiredSkills).SingleAsync();
        var count = await context.Enrollments.CountAsync(enrollment => enrollment.Status == EnrollmentStatus.Accepted);
        Assert.IsLessThanOrEqualTo(tournament.Capacity, count);
        if(requiredSkill)
        {
            Assert.AreEqual(tournament.RequiredSkills.Count == 0 ? 1 : 0, count);
        }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Should_RevalidateTournamentRules_When_EnrollmentCompetesWithTournamentModification(bool requiredSkill)
    {
        await using var database = await SqlServerTestDatabase.CreateAsync();
        var (tournamentId, organizerId, playerId, skillId) = await SeedAsync(database, requiredSkill);
        var barrier = new EnrollmentReadBarrier();
        await using var app = SqlServerTestApplication.Create(database, barrier);
        await app.StartAsync();
        var address = new Uri(app.Urls.Single());
        using var player = CreateClient(address, playerId, Role.Player);
        using var manager = CreateClient(address, organizerId, requiredSkill ? Role.Organizer : Role.Administrator);

        var responses = await Task.WhenAll(player.PostAsync($"/api/tournaments/{tournamentId}/enrollments", null),
            ModifyAsync(manager, tournamentId, organizerId, skillId, requiredSkill));
        using var enrollmentResult = responses[0];
        using var modificationResult = responses[1];

        Assert.HasCount(1, responses.Where(response => response.StatusCode == HttpStatusCode.Conflict).ToList());
        Assert.HasCount(1, responses.Where(response => response.StatusCode is HttpStatusCode.Created or HttpStatusCode.OK)
            .ToList());
        Assert.IsGreaterThanOrEqualTo(3, barrier.Reads);
        await AssertConsistentAsync(database, requiredSkill);
    }
}
