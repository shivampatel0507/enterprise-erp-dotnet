using System.Net;
using System.Text.Json;
using ERP.Application.Interfaces;
using ERP.Domain.Common;
using ERP.Infrastructure.Logging;

namespace ERP.WebApi.Middleware;

public class ErpErrorLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErpErrorLoggingMiddleware> _logger;

    public ErpErrorLoggingMiddleware(RequestDelegate next, ILogger<ErpErrorLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IErpAuditLogger auditLogger)
    {
        var correlationId = context.TraceIdentifier;

        try
        {
            await _next(context);
        }
        catch (DomainException domEx)
        {
            _logger.LogWarning("[ERP DOMAIN VALIDATION FAILED] CorrelationId: {CorrelationId} | ErrorCode: {ErrorCode} | Details: {Message}",
                correlationId, domEx.ErrorCode, domEx.Message);

            await WriteJsonResponseAsync(context, HttpStatusCode.BadRequest, new
            {
                Success = false,
                CorrelationId = correlationId,
                ErrorCode = domEx.ErrorCode,
                ErrorMessage = domEx.Message,
                Timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            // Analyze RDBMS Database exception details
            var dbDiagnostics = DbExceptionAnalyzer.AnalyzeException(ex);

            await auditLogger.LogDatabaseErrorAsync(ex, $"{context.Request.Method} {context.Request.Path}", correlationId);

            _logger.LogError(ex, "[ERP SYSTEM CRITICAL FAULT] CorrelationId: {CorrelationId} | Engine: {Engine} | DBA Diagnostic: {Diagnostic}",
                correlationId, dbDiagnostics.DatabaseEngine, dbDiagnostics.DBADiagnostic);

            await WriteJsonResponseAsync(context, HttpStatusCode.InternalServerError, new
            {
                Success = false,
                CorrelationId = correlationId,
                ErrorCode = dbDiagnostics.ErrorCode,
                ErrorMessage = dbDiagnostics.UserFriendlyMessage,
                Severity = dbDiagnostics.Severity,
                DBADiagnosticInfo = dbDiagnostics.DBADiagnostic, // Included for ERP DBA / Support showcase
                Timestamp = DateTime.UtcNow
            });
        }
    }

    private static async Task WriteJsonResponseAsync(HttpContext context, HttpStatusCode statusCode, object payload)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;
        var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, jsonOptions));
    }
}
