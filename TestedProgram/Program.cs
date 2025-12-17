using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IMongoClient>(provider =>
{
    var config = provider.GetRequiredService<IConfiguration>();
    var mongoConnectionString = config.GetConnectionString("MongoDB");
    return new MongoClient(mongoConnectionString);
});
builder.Services.AddTransient(provider =>
{
    var client = provider.GetRequiredService<IMongoClient>();
    return client.GetDatabase("admin");
});
builder.Services.AddTransient(provider =>
{
    var database = provider.GetRequiredService<IMongoDatabase>();
    return database.GetCollection<TestDocument>("test_document");
});

BsonClassMap.TryRegisterClassMap<TestDocument>(map =>
{
    map.MapIdField(_ => _.Id);
    map.AutoMap();
});

var app = builder.Build();

app.MapGet("/", async (IMongoCollection<TestDocument> collection, CancellationToken cancellationToken) =>
{
    var documents = await collection.Find(_ => true).ToListAsync(cancellationToken);
    return Results.Ok(documents
        .Select(doc => doc.Message)
        .ToList());
});

app.Run();

public sealed record TestDocument
(
    ObjectId Id,
    string Message
);