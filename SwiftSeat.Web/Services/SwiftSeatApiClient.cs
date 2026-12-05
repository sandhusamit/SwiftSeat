namespace SwiftSeat.Web.Services
{
    public class SwiftSeatApiClient
    {
        private readonly HttpClient _httpClient;

        // Inject the configured HTTP client
        public SwiftSeatApiClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // Check whether the API is ready
        public async Task<bool> IsHealthyAsync()
        {
            try
            {
                using var response = await _httpClient
                    .GetAsync("health/ready");

                return response.IsSuccessStatusCode;
            }
            catch (HttpRequestException)
            {
                return false;
            }
            catch (TaskCanceledException)
            {
                return false;
            }
        }
    }
}