using SwiftSeat.Web.Configuration;
using SwiftSeat.Web.Services;

namespace SwiftSeat.Web
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Register MVC services
            builder.Services.AddControllersWithViews();

            // Retrieve API configuration
            var apiSettings = builder.Configuration
                .GetSection("ApiSettings")
                .Get<ApiSettings>()
                ?? throw new InvalidOperationException(
                    "API configuration is missing.");

            // Register typed HTTP client
            builder.Services.AddHttpClient<SwiftSeatApiClient>(client =>
            {
                client.BaseAddress = new Uri(apiSettings.BaseUrl);

                client.Timeout = TimeSpan.FromSeconds(
                    apiSettings.TimeoutSeconds);

                // Attach Apigee API key when configured
                if (!string.IsNullOrWhiteSpace(apiSettings.ApiKey))
                {
                    client.DefaultRequestHeaders.Add(
                        "x-api-key", apiSettings.ApiKey);
                }
            });

            var app = builder.Build();

            // Production error handling
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            // Configurable HTTPS redirection
            if (app.Configuration.GetValue<bool>(
                "HttpsRedirection:Enabled", true))
            {
                app.UseHttpsRedirection();
            }

            // Enable routing
            app.UseRouting();

            // Enable authorization
            app.UseAuthorization();

            // Map static assets
            app.MapStaticAssets();

            // Register MVC controller routes
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}