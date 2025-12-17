using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Shouldly;

namespace Tests;

public class Test__AppFactoryWithContainers
(
    WebAppFactoryWithContainers webAppFactory
) :
    IClassFixture<WebAppFactoryWithContainers>
{
    [Fact]
    public async Task RootRoute_Test()
    {
        var testDocuments = webAppFactory.Services.GetRequiredService<IMongoCollection<TestDocument>>();
        await testDocuments.InsertOneAsync(new TestDocument
        (
            ObjectId.GenerateNewId(), 
            "Hello, World!"
        ));

        // Act
        var response = await webAppFactory.CreateClient().GetAsync("/");
        
        // Assert
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);
        var messages = await response.Content.ReadFromJsonAsync<List<string>>();

        messages.ShouldNotBeNull();
        messages.Count.ShouldBe(1);
        messages[0].ShouldBe("Hello, World!");
    }
}
