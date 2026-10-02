using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WebApi;
using WebApi.Controllers;

namespace TestAPI;

[TestClass]
public class BattlesControllerTests
{
    [TestMethod]
    public void Should_ReturnUnauthorized_When_SkillLaunchTokenIsMissing()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(TournamentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);
        using var app = builder.Build();
        app.MapControllers();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/battles/{Guid.NewGuid()}/skills");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
    }
}
