using Microsoft.AspNetCore.Mvc;
using SwiftSeat.Web.Services;

namespace SwiftSeat.Web.Controllers
{
    public class HealthController : Controller
    {
        private readonly SwiftSeatApiClient _apiClient;

        public HealthController(SwiftSeatApiClient apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<IActionResult> Index()
        {
            bool isHealthy = await _apiClient.IsHealthyAsync();

            return View(isHealthy);
        }
    }
}