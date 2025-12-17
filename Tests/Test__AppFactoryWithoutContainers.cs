using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Shouldly;
using Testcontainers.MongoDb;

namespace Tests;

public class Test__AppFactoryWithoutContainers : 
    IClassFixture<WebApplicationFactory<Program>>,
    IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _webAppFactory;
    private MongoDbContainer _mongoDbContainer;

    public Test__AppFactoryWithoutContainers(WebApplicationFactory<Program> webAppFactory)
    {
        _mongoDbContainer = new MongoDbBuilder()
            .WithImage("mongo:latest")
            .WithCleanUp(true)
            .Build();

        _webAppFactory = webAppFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((context, config) =>
            {
                config.AddInMemoryCollection(
                [
                    new("ConnectionStrings:MongoDB", _mongoDbContainer.GetConnectionString())
                ]);
            });
        });
    }

    public async Task DisposeAsync()
    {
        await _webAppFactory.DisposeAsync();
        await _mongoDbContainer.DisposeAsync();
    }

    public async Task InitializeAsync()
    {
        await _mongoDbContainer.StartAsync();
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
