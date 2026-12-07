using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using SwiftSeat.API.Security;
using SwiftSeat.Data.Repositories;
using Microsoft.AspNetCore.Identity;
using SwiftSeat.Data.Entities;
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
            // Optional TLS endpoint for the restricted cloud demonstration.
            var pfx = builder.Configuration["DemoTls:PfxBase64"];
            if (!string.IsNullOrWhiteSpace(pfx))
            {
                var certificate = System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadPkcs12(
                    Convert.FromBase64String(pfx), builder.Configuration["DemoTls:Password"],
                    System.Security.Cryptography.X509Certificates.X509KeyStorageFlags.EphemeralKeySet);
                builder.WebHost.ConfigureKestrel(options =>
                    options.ListenAnyIP(8080, listener => listener.UseHttps(certificate)));
            }


            // ==========================================
            // Cloud Database Configuration (US04)
            // ==========================================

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

            // ==========================================
            // API Services (US05-US08)
            // ==========================================

            builder.Services.AddControllers();

            builder.Services.AddScoped<IUserRepository, UserRepository>();
            builder.Services.AddScoped<IEventRepository, EventRepository>();
            builder.Services.AddScoped<IBookingRepository, BookingRepository>();

            builder.Services.AddScoped<CloudRepositories>();

            builder.Services.AddScoped<ISeatHoldRepository>(
                s => s.GetRequiredService<CloudRepositories>());

            builder.Services.AddScoped<ISeatInventoryRepository>(
                s => s.GetRequiredService<CloudRepositories>());

            builder.Services.AddScoped<IActivityLogRepository>(
                s => s.GetRequiredService<CloudRepositories>());

            builder.Services.AddScoped<SwiftSeat.API.Services.TicketDelivery>();

            // ==========================================
            // Authentication and Authorization (US05)
            // ==========================================

            builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
            builder.Services.AddSingleton<TokenService>();

            var jwtKey = builder.Configuration["Jwt:Key"];

            if (string.IsNullOrEmpty(jwtKey) && builder.Environment.IsDevelopment())
            {
                jwtKey = Convert.ToBase64String(
                    System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
            }

            if (string.IsNullOrEmpty(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
            {
                throw new InvalidOperationException(
                    "Configure Jwt:Key (at least 32 bytes).");
            }

            builder.Configuration["Jwt:Key"] = jwtKey;

            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(o =>
                {
                    o.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = "SwiftSeat",
                        ValidateAudience = true,
                        ValidAudience = "SwiftSeat.Web",
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(jwtKey)),
                        ClockSkew = TimeSpan.Zero
                    };

                    o.Events = new JwtBearerEvents
                    {
                        OnTokenValidated = async ctx =>
                        {
                            var id = ctx.Principal?
                                .FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?
                                .Value;

                            var role = ctx.Principal?
                                .FindFirst(System.Security.Claims.ClaimTypes.Role)?
                                .Value;

                            var db = ctx.HttpContext.RequestServices
                                .GetRequiredService<SwiftSeatDbContext>();

                            if (!int.TryParse(id, out var userId) ||
                                string.IsNullOrWhiteSpace(role) ||
                                !await db.Users.AnyAsync(u =>
                                    u.UserId == userId &&
                                    u.IsActive &&
                                    u.Role == role))
                            {
                                ctx.Fail("Account inactive or changed");
                            }
                        }
                    };
                });

            builder.Services.AddAuthorization();

            builder.Services.AddAutoMapper(
                cfg => { },
                typeof(SwiftSeat.API.Mapping.DomainMappingProfile).Assembly);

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
                    "Storage configuration is missing.");

            switch (storageOptions.Provider)
            {
                case "Local":
                    builder.Services.AddSingleton<IFileStorage>(
                        _ => new LocalFileStorage(storageOptions));
                    break;

                case "AWS":
                    if (string.IsNullOrWhiteSpace(storageOptions.BucketName))
                    {
                        throw new InvalidOperationException(
                            "Storage:BucketName is required.");
                    }

                    builder.Services.AddSingleton<Amazon.S3.IAmazonS3>(
                        _ => new Amazon.S3.AmazonS3Client(
                            RegionEndpoint.GetBySystemName(storageOptions.Region)));

                    builder.Services.AddSingleton<IFileStorage>(
                        s => new S3FileStorage(
                            s.GetRequiredService<Amazon.S3.IAmazonS3>(),
                            storageOptions));

                    break;

                default:
                    throw new InvalidOperationException(
                        "Unsupported file storage provider.");
            }

            // ==========================================
            // DynamoDB Configuration (#18)
            // ==========================================

            var dynamoOptions = builder.Configuration
                .GetSection("DynamoDB")
                .Get<DynamoDbOptions>()
                ?? throw new InvalidOperationException(
                    "DynamoDB configuration is missing.");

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
                            }));

                    break;

                case "AWS":
                    builder.Services.AddSingleton<IAmazonDynamoDB>(
                        _ => new AmazonDynamoDBClient(
                            RegionEndpoint.GetBySystemName(dynamoOptions.Region)));

                    break;

                default:
                    throw new InvalidOperationException(
                        "Unsupported DynamoDB provider.");
            }

            // ==========================================
            // Build Application
            // ==========================================

            var app = builder.Build();

            // One-off database migration (US04/US09)
            if (args.Contains("--migrate"))
            {
                using var scope = app.Services.CreateScope();

                var db = scope.ServiceProvider
                    .GetRequiredService<SwiftSeatDbContext>();

                await db.Database.MigrateAsync();

                Console.WriteLine("Database migration completed.");
                return;
            }

            // Explicit development initialization (#30)
            // Explicit, isolated synthetic-data initialization; never an HTTP endpoint.
            if (args.Contains("--seed-cloud"))
            {
                var password = app.Configuration["CloudSeed:Password"];
                if (!app.Environment.IsProduction() ||
                    !app.Configuration.GetValue<bool>("CloudSeed:Enabled") ||
                    storageOptions.Provider != "AWS" || dynamoOptions.Provider != "AWS" ||
                    string.IsNullOrWhiteSpace(password) || password.Length < 16)
                    throw new InvalidOperationException("Cloud demo seed requires explicit enablement, AWS providers and a private password of at least 16 characters.");
                await SwiftSeat.API.Initialization.DevelopmentInitializer.RunAsync(app.Services, password);
                return;
            }
            if (args.Contains("--seed"))
            {
                if (!app.Environment.IsDevelopment())
                {
                    throw new InvalidOperationException(
                        "Seeding is restricted to Development.");
                }

                if (storageOptions.Provider != "Local" ||
                    dynamoOptions.Provider != "Local")
                {
                    throw new InvalidOperationException(
                        "Demo seeding requires local storage providers.");
                }

                await SwiftSeat.API.Initialization.DevelopmentInitializer
                    .RunAsync(app.Services);

                return;
            }

            // ==========================================
            // HTTP Request Pipeline
            // ==========================================

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            if (app.Configuration.GetValue<bool>(
                "HttpsRedirection:Enabled", true))
            {
                app.UseHttpsRedirection();
            }

            app.UseAuthentication();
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