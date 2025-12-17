using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Shouldly;
using Testcontainers.MongoDb;
using Testcontainers.Redis;

namespace Tests;

public class Test__AppFactoryWithoutContainers : 
    IClassFixture<WebApplicationFactory<Program>>,
    IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _webAppFactory;
    private readonly MongoDbContainer _mongoDbContainer;
    private readonly RedisContainer _redisContainer;

    public Test__AppFactoryWithoutContainers(WebApplicationFactory<Program> webAppFactory)
    {
        _mongoDbContainer = new MongoDbBuilder()
            .WithImage("mongo:latest")
            .WithCleanUp(true)
            .Build();
        _redisContainer = new RedisBuilder()
            .WithImage("redis:latest")
            .WithCleanUp(true)
            .Build();

        _webAppFactory = webAppFactory.WithWebHostBuilder(builder =>
        {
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
        });
    }

    public async Task DisposeAsync()
    {
        await Task.WhenAll(
            _webAppFactory.DisposeAsync().AsTask(),
            _mongoDbContainer.DisposeAsync().AsTask(),
            _redisContainer.DisposeAsync().AsTask());
    }

    public Task InitializeAsync()
    {
        return Task.WhenAll(
            _mongoDbContainer.StartAsync(),
            _redisContainer.StartAsync());
    }

    [Fact]
    public async Task RootRoute_Test()
    {
        var testDocuments = _webAppFactory.Services.GetRequiredService<IMongoCollection<TestDocument>>();
        await testDocuments.InsertOneAsync(new TestDocument
        (
            ObjectId.GenerateNewId(), 
            "Hello, World!"
        ));

        // Act
        var response = await _webAppFactory.CreateClient().GetAsync("/");
        
        // Assert
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);
        var messages = await response.Content.ReadFromJsonAsync<List<string>>();

        messages.ShouldNotBeNull();
        messages.Count.ShouldBe(1);
        messages[0].ShouldBe("Hello, World!");
    }
}
