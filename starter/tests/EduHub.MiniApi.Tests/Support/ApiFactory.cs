
using EduHub.MiniApi.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EduHub.MiniApi.Tests.Support;

/// <summary>
/// Runs the real API in memory.
/// PostgreSQL is replaced by FakeEduHubRepository and Redis by an in-memory cache.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public FakeEduHubRepository Repository { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Replace PostgreSQL repository with an in-memory repository.
            services.RemoveAll<IEduHubRepository>();
            services.AddSingleton<IEduHubRepository>(Repository);

            // Replace Redis with an in-memory cache for testing.
            services.RemoveAll<IDistributedCache>();
            services.AddDistributedMemoryCache();
        });
    }
}
