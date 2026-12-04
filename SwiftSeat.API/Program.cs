using Amazon;
using Amazon.DynamoDBv2;
using Amazon.Runtime;
using SwiftSeat.Data.Configuration;
using SwiftSeat.Data.Storage;

namespace SwiftSeat.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Register API services
            builder.Services.AddControllers();
            builder.Services.AddSwaggerGen();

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

            // Configure the HTTP request pipeline
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}