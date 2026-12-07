using SwiftSeat.Web.Configuration;
using SwiftSeat.Web.Services;

namespace SwiftSeat.Web
{
    public class Program
    {
        public static void Main(string[] args)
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


            // Register MVC services
            builder.Services.AddControllersWithViews(o=>o.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(o=>{o.Cookie.HttpOnly=true;o.Cookie.IsEssential=true;o.Cookie.SecurePolicy=builder.Environment.IsDevelopment()?CookieSecurePolicy.SameAsRequest:CookieSecurePolicy.Always;});
            builder.Services.AddAuthentication("SwiftSeatCookie").AddCookie("SwiftSeatCookie",o=>{o.LoginPath="/Accounts/Login";o.Cookie.HttpOnly=true;o.Cookie.SecurePolicy=builder.Environment.IsDevelopment()?CookieSecurePolicy.SameAsRequest:CookieSecurePolicy.Always;});
            builder.Services.AddAuthorization();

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
            app.UseSession();
            app.UseAuthentication();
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