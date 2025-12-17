using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.MongoDb;

namespace Tests;

public sealed class WebAppFactoryWithContainers : WebApplicationFactory<Program>, IAsyncLifetime
{
    private MongoDbContainer _mongoDbContainer = null!;

    public WebAppFactoryWithContainers()
    {
        _mongoDbContainer = new MongoDbBuilder()
            .WithImage("mongo:latest")
            .WithCleanUp(true)
            .Build();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(
            [
                new("ConnectionStrings:MongoDB", _mongoDbContainer.GetConnectionString())
            ]);
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await _mongoDbContainer.DisposeAsync();
        await base.DisposeAsync();
    }

    public async Task InitializeAsync()
    {
        await _mongoDbContainer.StartAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _mongoDbContainer.StopAsync();
    }
}