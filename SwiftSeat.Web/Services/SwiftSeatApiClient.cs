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

        public async Task<HttpResponseMessage> SendAsync(HttpMethod method,string path,object? body=null,string? token=null) {
            using var request=new HttpRequestMessage(method,path);
            if(body!=null) request.Content=System.Net.Http.Json.JsonContent.Create(body);
            if(!string.IsNullOrEmpty(token)) request.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",token);
            return await _httpClient.SendAsync(request);
        }
        public async Task<HttpResponseMessage> UploadAsync(string path,IFormFile file,string? token)
        {
            using var content=new MultipartFormDataContent();
            using var stream=file.OpenReadStream();
            content.Add(new StreamContent(stream),"file",file.FileName);
            using var request=new HttpRequestMessage(HttpMethod.Post,path){Content=content};
            if(!string.IsNullOrEmpty(token)) request.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",token);
            return await _httpClient.SendAsync(request);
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
