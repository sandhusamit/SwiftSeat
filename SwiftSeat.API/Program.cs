using Amazon;
using Amazon.DynamoDBv2;
using Amazon.Runtime;
using SwiftSeat.Data.Configuration;
using SwiftSeat.Data.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using SwiftSeat.Data.Persistence;
using SwiftSeat.API.Health;


namespace SwiftSeat.API
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            // Construct the cloud database connection string
            // using credentials injected by ECS.
            var dbHost = builder.Configuration["Database:Host"];
            var dbUser = builder.Configuration["Database:Username"];
            var dbPassword = builder.Configuration["Database:Password"];

            if (!string.IsNullOrWhiteSpace(dbHost))
            {
                var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder
                {
                    DataSource = $"{dbHost},1433",
                    InitialCatalog = "SwiftSeatDb",
                    UserID = dbUser,
                    Password = dbPassword,
                    Encrypt = true,
                    TrustServerCertificate = false,
                    ConnectTimeout = 10
                };

                builder.Configuration["ConnectionStrings:SwiftSeatDb"] =
                    connection.ConnectionString;
            }
            // Register API services
            builder.Services.AddControllers();
            builder.Services.AddSwaggerGen();
            // ==========================================
            // SQL Server Configuration (#19)
            // ==========================================

            builder.Services.AddDbContext<SwiftSeatDbContext>(options =>
            {
                var connectionString = builder.Configuration
                    .GetConnectionString("SwiftSeatDb")
                    ?? throw new InvalidOperationException(
                        "SQL Server connection string is missing.");

                options.UseSqlServer(connectionString);
            });

            // ==========================================
            // Health Checks (#19)
            // ==========================================

            builder.Services.AddHealthChecks()
                .AddCheck<SqlServerHealthCheck>(
                    "sqlserver",
                    tags: new[] { "ready" },
                    timeout: TimeSpan.FromSeconds(5));
            // ==========================================
            // File Storage Configuration (#18)
            // ==========================================

            var storageOptions = builder.Configuration
                .GetSection("Storage")
                .Get<StorageOptions>()
                ?? throw new InvalidOperationException(
                    "Storage configuration is missing."
                );

            // Select the configured file storage provider
            switch (storageOptions.Provider)
            {
                case "Local":
                    builder.Services.AddSingleton<IFileStorage>(
                        _ => new LocalFileStorage(storageOptions)
                    );
                    break;

                default:
                    throw new InvalidOperationException(
                        "Unsupported file storage provider."
                    );
            }

            // ==========================================
            // DynamoDB Configuration (#18)
            // ==========================================

            var dynamoOptions = builder.Configuration
                .GetSection("DynamoDB")
                .Get<DynamoDbOptions>()
                ?? throw new InvalidOperationException(
                    "DynamoDB configuration is missing."
                );

            // Select the configured DynamoDB provider
            switch (dynamoOptions.Provider)
            {
                case "Local":
                    builder.Services.AddSingleton<IAmazonDynamoDB>(
                        _ => new AmazonDynamoDBClient(
                            new BasicAWSCredentials("local", "local"),
                            new AmazonDynamoDBConfig
                            {
                                ServiceURL = dynamoOptions.ServiceUrl,
                                AuthenticationRegion = dynamoOptions.Region
                            }
                        )
                    );
                    break;

                case "AWS":
                    builder.Services.AddSingleton<IAmazonDynamoDB>(
                        _ => new AmazonDynamoDBClient(
                            RegionEndpoint.GetBySystemName(
                                dynamoOptions.Region
                            )
                        )
                    );
                    break;

                default:
                    throw new InvalidOperationException(
                        "Unsupported DynamoDB provider."
                    );
            }

            // ==========================================
            // Build Application
            // ==========================================

            var app = builder.Build();
            // Apply database migrations as a one-off deployment operation.
            if (args.Contains("--migrate"))
            {
                using var scope = app.Services.CreateScope();

                var db = scope.ServiceProvider
                    .GetRequiredService<SwiftSeatDbContext>();

                await db.Database.MigrateAsync();

                Console.WriteLine("Database migration completed.");
                return;
            }
            // Configure the HTTP request pipeline
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // Enable HTTPS redirection unless explicitly disabled
            if (app.Configuration.GetValue<bool>("HttpsRedirection:Enabled", true))
            {
                app.UseHttpsRedirection();
            }

            app.UseAuthorization();

            app.MapControllers();

            // Liveness: Is the API running?
            app.MapHealthChecks("/health/live", new HealthCheckOptions
            {
                Predicate = _ => false
            });

            // Readiness: Are required dependencies available?
            app.MapHealthChecks("/health/ready", new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("ready")
            });

            await app.RunAsync();
        }
    }
}