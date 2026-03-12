using InventoryManagementApi.Data;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace InventoryManagementApi.Controllers;

[ApiController]
public class HealthController : ControllerBase
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public HealthController(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <summary>
    /// สถานะ API
    /// </summary>
    [HttpGet("/health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Health()
    {
        return Ok(new
        {
            status = "healthy",
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// สถานะพร้อม DB + Redis latency
    /// </summary>
    [HttpGet("/health/detail")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> HealthDetail(CancellationToken cancellationToken)
    {
        var dbResult = await CheckDatabaseAsync(cancellationToken);

        var overall = dbResult.healthy ? "healthy" : "degraded";

        return dbResult.healthy
            ? Ok(BuildDetailResponse(overall, dbResult))
            : StatusCode(StatusCodes.Status503ServiceUnavailable, BuildDetailResponse(overall, dbResult));
    }

    /// <summary>
    /// Kubernetes readiness probe — ตรวจว่าพร้อมรับ traffic (DB ต้องเชื่อมต่อได้)
    /// </summary>
    [HttpGet("/ready")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Ready(CancellationToken cancellationToken)
    {
        var dbResult = await CheckDatabaseAsync(cancellationToken);

        if (!dbResult.healthy)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { status = "not_ready", reason = dbResult.error });

        return Ok(new { status = "ready" });
    }

    /// <summary>
    /// Kubernetes liveness probe — ตรวจว่า process ยังทำงานอยู่
    /// </summary>
    [HttpGet("/live")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Live()
    {
        return Ok(new { status = "alive" });
    }

    // ---------------------------------------------------------------------------

    private async Task<(bool healthy, long latencyMs, string? error)> CheckDatabaseAsync(CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            await using var conn = _connectionFactory.Create();
            await conn.OpenAsync(cancellationToken);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT 1";
            await cmd.ExecuteScalarAsync(cancellationToken);
            sw.Stop();
            return (true, sw.ElapsedMilliseconds, null);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return (false, sw.ElapsedMilliseconds, ex.Message);
        }
    }

    private static object BuildDetailResponse(string overall, (bool healthy, long latencyMs, string? error) db)
    {
        return new
        {
            status = overall,
            timestamp = DateTime.UtcNow,
            dependencies = new
            {
                database = new
                {
                    status = db.healthy ? "healthy" : "unhealthy",
                    latency_ms = db.latencyMs,
                    error = db.error
                },
                redis = new
                {
                    status = "not_configured"
                }
            }
        };
    }
}
