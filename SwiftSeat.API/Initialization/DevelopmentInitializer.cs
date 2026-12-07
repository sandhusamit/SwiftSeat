using Amazon.DynamoDBv2;
using SwiftSeat.Data.Persistence;
using SwiftSeat.Data.Storage;

namespace SwiftSeat.API.Initialization;

public static class DevelopmentInitializer
{
    public static async Task RunAsync(IServiceProvider services, string? cloudPassword = null)
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<SwiftSeatDbContext>();

        var dynamo = scope.ServiceProvider
            .GetRequiredService<IAmazonDynamoDB>();

        var storage = scope.ServiceProvider
            .GetRequiredService<IFileStorage>();

        Console.WriteLine("=== SwiftSeat Development Initialization ===");

        await DatabaseSeeder.SeedAsync(db, cloudPassword);
        await DynamoDbSeeder.SeedAsync(dynamo, db, manageTables: cloudPassword == null);
        await FileStorageSeeder.SeedAsync(storage, db);

        Console.WriteLine("=== INITIALIZATION COMPLETE ===");
    }
}
