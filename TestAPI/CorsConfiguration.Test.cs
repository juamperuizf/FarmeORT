using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WebApi;

namespace TestAPI;

[TestClass]
public class CorsConfigurationTests
{
    [TestMethod]
    public void Should_AllowConfiguredFrontendOrigin_When_RequestingPublicEndpoint()
    {
        const string origin = "http://localhost:4200";
        using var app = CreateApplication(origin);
        app.Start();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var request = new HttpRequestMessage(HttpMethod.Get, "/test/cors");
        request.Headers.Add("Origin", origin);

        using var response = client.Send(request);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        Assert.IsTrue(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowedOrigins));
        CollectionAssert.AreEqual(new[] { origin }, allowedOrigins.ToArray());
    }

    private static WebApplication CreateApplication(params string[] origins)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(origins.Select((origin, index) =>
            new KeyValuePair<string, string?>($"Cors:AllowedOrigins:{index}", origin)));
        builder.Services.AddFarmeOrtCors(builder.Configuration);
        var app = builder.Build();
        app.UseCors();
        app.MapGet("/test/cors", () => Results.NoContent());
        return app;
    }
}
