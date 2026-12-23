
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace CivicComplaint.Infrastructure.Persistence.MongoDb;

public static class MongoDbServiceExtensions
{
    public static IServiceCollection AddMongoDb(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var mongoSettings = configuration
            .GetSection(MongoDbSettings.SectionName)
            .Get<MongoDbSettings>();

        if (mongoSettings is null ||
            string.IsNullOrWhiteSpace(mongoSettings.ConnectionString) ||
            string.IsNullOrWhiteSpace(mongoSettings.DatabaseName))
        {
            throw new InvalidOperationException(
                "MongoDB configuration is missing or invalid.");
        }

        services.AddSingleton<IMongoClient>(
            _ => new MongoClient(mongoSettings.ConnectionString));

        services.AddSingleton<IMongoDatabase>(serviceProvider =>
        {
            var client = serviceProvider.GetRequiredService<IMongoClient>();
            return client.GetDatabase(mongoSettings.DatabaseName);
        });

        return services;
    }
}
