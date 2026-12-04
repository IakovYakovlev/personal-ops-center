using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PersonalOpsCenter.Api.Data.Repositories.GuestSessions;

namespace PersonalOpsCenter.Api.Tests;

public sealed class GuestSessionApiFactory : WebApplicationFactory<Program>
{
    public GuestSessionApiFactory()
    {
        SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        SessionRepository = new InMemoryGuestSessionRepository();
    }

    public string SigningKey { get; }

    public InMemoryGuestSessionRepository SessionRepository { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration(
            (_, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["Jwt:Issuer"] = "PersonalOpsCenter.Tests",
                        ["Jwt:Audience"] = "PersonalOpsCenter.Tests.Client",
                        ["Jwt:SigningKey"] = SigningKey
                    });
            });
        builder.ConfigureTestServices(
            services =>
            {
                services.RemoveAll<IGuestSessionRepository>();
                services.AddSingleton<IGuestSessionRepository>(SessionRepository);
            });
    }
}
