using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using server.Data;

namespace server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HealthController : ControllerBase
    {
        private static readonly TimeSpan DatabaseTimeout = TimeSpan.FromSeconds(5);

        private readonly AppDbContext _context;

        public HealthController(AppDbContext context)
        {
            _context = context;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Get()
        {
            using var cts = new CancellationTokenSource(DatabaseTimeout);

            bool databaseUp;
            try
            {
                databaseUp = await _context.Database.CanConnectAsync(cts.Token);
            }
            catch (Exception)
            {
                // Przekroczony limit lub błąd połączenia; szczegółów nie zwracamy klientowi.
                databaseUp = false;
            }

            return databaseUp
                ? Ok(new { status = "healthy", database = "up" })
                : StatusCode(StatusCodes.Status503ServiceUnavailable, new { status = "unhealthy", database = "down" });
        }
    }
}
