using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DataAccess.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Shared.Validation;
using IBusinessLogic;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Models;
using Moq;
using WebApi;
using WebApi.Controllers;

namespace TestAPI;

[TestClass]
public class RequiredSkillsControllerTests
{
    private readonly Mock<IRequiredSkillService> _requiredSkillService = new();

    private static Skill CreateSkill()
    {
        var (skill, _) = Skill.Create("SIXSEVEN", "Six-Seven", "Skill de ejemplo con descripcion suficiente", "Meme", 3);
        Assert.IsNotNull(skill);
        return skill;
    }

    private static string TokenFor(Guid userId, Role role)
    {
        return new JwtTokenGenerator(TestJwt.SigningKey).GenerateToken(userId, role);
    }

    private WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(RequiredSkillsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);
        builder.Services.AddSingleton(_requiredSkillService.Object);

        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public async Task Should_ReturnOkWithRequiredSkills_When_OrganizerPostsRequiredSkill()
    {
        var organizerId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var skill = CreateSkill();
        _requiredSkillService.Setup(s => s.AddRequiredSkill(organizerId, tournamentId, It.IsAny<RequiredSkillRequest>()))
            .ReturnsAsync(([skill], new Notification()));
        await using var app = CreateApplication();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFor(organizerId, Role.Organizer));

        using var result = await client.PostAsJsonAsync($"/api/tournaments/{tournamentId}/required-skills",
            new RequiredSkillRequest(skill.Id));

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<List<SkillResponse>>();
        Assert.IsNotNull(response);
        Assert.HasCount(1, response);
        Assert.AreEqual(skill.Id, response[0].Id);
    }
}
