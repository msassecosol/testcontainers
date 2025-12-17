using System.Text.Json;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IMongoClient>(provider =>
{
    var config = provider.GetRequiredService<IConfiguration>();
    var mongoConnectionString = config.GetConnectionString("MongoDB");
    return new MongoClient(mongoConnectionString);
});
builder.Services.AddSingleton<IConnectionMultiplexer>(provider =>
{
    var config = provider.GetRequiredService<IConfiguration>();
    var redisConnectionString = config.GetConnectionString("Redis");
    return ConnectionMultiplexer.Connect(redisConnectionString!);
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

app.MapGet("/", async (IConnectionMultiplexer redis, IMongoCollection<TestDocument> collection, CancellationToken cancellationToken) =>
{
    var db = redis.GetDatabase();
    var cacheKey = "documents:all";
    
    // Try to get from cache
    var cached = await db.StringGetAsync(cacheKey);
    if (cached.HasValue)
    {
        return Results.Ok(JsonSerializer.Deserialize<List<string>>((string)cached!));
    }
    
    // Get from database
    var documents = await collection.Find(_ => true).ToListAsync(cancellationToken);
    var messages = documents.Select(doc => doc.Message).ToList();
    
    // Store in cache with 60 second expiration
    await db.StringSetAsync(cacheKey, JsonSerializer.Serialize(messages), TimeSpan.FromSeconds(60));
    
    return Results.Ok(messages);
});

app.Run();

public sealed record TestDocument
(
    ObjectId Id,
    string Message
);