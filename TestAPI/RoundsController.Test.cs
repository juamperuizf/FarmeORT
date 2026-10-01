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
public class RoundsControllerTests
{
    private static WebApplication CreateApplication()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddFarmeOrtControllers().AddApplicationPart(typeof(TournamentsController).Assembly);
        builder.Services.AddFarmeOrtAuthorization(TestJwt.SigningKey);

        var app = builder.Build();
        app.MapControllers();
        return app;
    }

    [TestMethod]
    public void Should_ReturnUnauthorized_When_RoundTokenIsMissing()
    {
        using var app = CreateApplication();
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tournaments/{Guid.NewGuid()}/rounds");

        using var result = client.Send(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        Assert.AreEqual("Bearer", result.Headers.WwwAuthenticate.SingleOrDefault()?.Scheme);
    }
}
