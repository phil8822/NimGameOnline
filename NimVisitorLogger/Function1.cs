using System;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace NimVisitorLogger;

public class Function1
{
    private readonly ILogger<Function1> _logger;

    public Function1(ILogger<Function1> logger)
    {
        _logger = logger;
    }

    [Function("RecordVisit")]
    public async Task<IActionResult> Run(
        [HttpTrigger(
            AuthorizationLevel.Anonymous,
            "post",
            Route = "visit")]
        HttpRequest req)
    {
        // Only accept requests from the configured web origin.
        string? allowedOrigin =
            Environment.GetEnvironmentVariable("NIM_ALLOWED_ORIGIN");

        string origin = req.Headers.Origin.ToString();

        if (string.IsNullOrWhiteSpace(allowedOrigin) ||
            !string.Equals(
                origin,
                allowedOrigin,
                StringComparison.OrdinalIgnoreCase))
        {
            return new StatusCodeResult(403);
        }

        string? connectionString =
            Environment.GetEnvironmentVariable(
                "NIM_SQL_CONNECTION");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            _logger.LogError(
                "SQL connection configuration is missing.");

            return new StatusCodeResult(503);
        }

        // DIAGNOSTIC: Check which forwarded IP headers are available.
        _logger.LogInformation(
            "X-Forwarded-For present: {Present}",
            req.Headers.ContainsKey("X-Forwarded-For"));

        _logger.LogInformation(
            "X-Azure-ClientIP present: {Present}",
            req.Headers.ContainsKey("X-Azure-ClientIP"));

        // Use the connection address supplied by the hosting
        // infrastructure, rather than trusting a client-supplied
        // IP address in the request body.
        IPAddress? remoteAddress =
            req.HttpContext.Connection.RemoteIpAddress;

        string? ipAddress =
            remoteAddress?.MapToIPv6().IsIPv4MappedToIPv6 == true
                ? remoteAddress.MapToIPv4().ToString()
                : remoteAddress?.ToString();

        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            _logger.LogWarning(
                "Visit received without an available IP address.");

            return new StatusCodeResult(503);
        }

        try
        {
            await using var connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync();

            const string sql = """
                INSERT INTO dbo.NimVisits
                    (IPAddress, EventType)
                VALUES
                    (@IPAddress, 'PageVisit');
                """;

            await using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@IPAddress",
                System.Data.SqlDbType.VarChar,
                45).Value = ipAddress;

            await command.ExecuteNonQueryAsync();

            //return new OkObjectResult(
            //    new { recorded = true });

            return new OkObjectResult(new
            {
                recorded = true,
                xForwardedForPresent =
                req.Headers.ContainsKey("X-Forwarded-For"),
                xAzureClientIpPresent =
                req.Headers.ContainsKey("X-Azure-ClientIP")
            });

        }
        catch (SqlException ex)
        {
            _logger.LogError(
                ex,
                "Unable to record Nim website visit.");

            return new StatusCodeResult(503);
        }
    }
}