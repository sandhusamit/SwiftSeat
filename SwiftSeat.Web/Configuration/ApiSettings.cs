namespace SwiftSeat.Web.Configuration
{
    public class ApiSettings
    {
        public string BaseUrl { get; set; }
            = "http://localhost:7101/";

        public int TimeoutSeconds { get; set; } = 5;

        public string? ApiKey { get; set; }
    }
}