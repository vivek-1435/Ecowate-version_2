using FoodBridge.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Web.Controllers;

[AllowAnonymous]
[Route("health")]
public class HealthController(ApplicationDbContext db, ILogger<HealthController> logger) : Controller
{
    [HttpGet("")]
    [HttpGet("nagios")]
    public async Task<IActionResult> Check()
    {
        try
        {
            var canConnect = await db.Database.CanConnectAsync();
            if (!canConnect)
            {
                return StatusCode(503, new
                {
                    status = "CRITICAL",
                    service = "FoodBridge.Web",
                    database = "Disconnected",
                    timestampUtc = DateTime.UtcNow
                });
            }

            await db.Database
                .SqlQueryRaw<string>("SELECT PostGIS_Version() AS \"Value\"")
                .FirstOrDefaultAsync();

            return Ok(new
            {
                status = "OK",
                service = "FoodBridge.Web",
                database = "Connected",
                timestampUtc = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "FoodBridge health check failed.");
            return StatusCode(503, new
            {
                status = "CRITICAL",
                service = "FoodBridge.Web",
                database = "Unavailable",
                timestampUtc = DateTime.UtcNow
            });
        }
    }
}
