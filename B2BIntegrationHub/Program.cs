using B2BIntegrationHub.Hubs;
using B2BIntegrationHub.Models;
using B2BIntegrationHub.Services;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

var connectionString = "mongodb://admin:secretpassword@localhost:27017/MongoDB?authSource=admin";

builder.Services.AddControllers();
builder.Services.AddSignalR();

builder.Services.AddSingleton<IMongoClient>(sp =>
    new MongoClient(connectionString));

var mongoDb = builder.Services.AddScoped(sp =>
{
    var client = sp.GetRequiredService<IMongoClient>();
    return client.GetDatabase("MongoDB");
});

builder.Services.AddScoped(sp =>
{
    var database = sp.GetRequiredService<IMongoDatabase>();
    return database.GetCollection<ProductItem>("Products");
});

builder.Services.AddScoped(sp =>
{
    var database = sp.GetRequiredService<IMongoDatabase>();
    return database.GetCollection<DeadLetterItem>("FailedPayloads");
});

builder.Services.AddScoped<WebhookService>();
builder.Services.AddScoped<MongoConnector>();

builder.Services.AddHostedService<DeadLetterProcessorBackgroundService>();
var app = builder.Build();

app.MapControllers();

app.MapHub<IntegrationHub>("/hubs/integration");

app.Run();
