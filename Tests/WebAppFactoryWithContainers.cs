using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.MongoDb;
using Testcontainers.Redis;

namespace Tests;

public sealed class WebAppFactoryWithContainers : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MongoDbContainer _mongoDbContainer;
    private readonly RedisContainer _redisContainer;

    public WebAppFactoryWithContainers()
    {
        _mongoDbContainer = new MongoDbBuilder()
            .WithImage("mongo:latest")
            .WithCleanUp(true)
            .Build();
        _redisContainer = new RedisBuilder()
            .WithImage("redis:latest")
            .WithCleanUp(true)
            .Build();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureAppConfiguration((context, config) =>
        {
            // Toto je jediná část, pro kterou podle mě má smysl vytvářet nějakou pomoc do Core. 
            // Přidání speciálí konfigurace configurace do IConfiguration.
            // Něco jako:
            // - Use(Master/Tenant - v případě AVy)MongoConnectionString
            // - UseMasterMongoConnectionString
            // - UseRedisConnectionOptions
            config.AddInMemoryCollection(
            [
                new("ConnectionStrings:MongoDB", _mongoDbContainer.GetConnectionString()),
                new("ConnectionStrings:Redis", _redisContainer.GetConnectionString())
            ]);
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await Task.WhenAll(
            _mongoDbContainer.DisposeAsync().AsTask(),
            _redisContainer.DisposeAsync().AsTask()
        );
        await base.DisposeAsync();
    }

    public Task InitializeAsync()
    {
        return Task.WhenAll(
            _mongoDbContainer.StartAsync(),
            _redisContainer.StartAsync());
    }

    Task IAsyncLifetime.DisposeAsync()
    {
        return Task.WhenAll(
            _mongoDbContainer.StopAsync(),
            _redisContainer.StopAsync());
    }
}