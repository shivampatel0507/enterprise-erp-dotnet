using ERP.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace ERP.Infrastructure.Logging;

public class ErpAuditLogger : IErpAuditLogger
{
    private readonly ILogger<ErpAuditLogger> _logger;

    public ErpAuditLogger(ILogger<ErpAuditLogger> logger)
    {
        _logger = logger;
    }

    public Task LogWorkflowEventAsync(string module, string entityName, string entityKey, string fromState, string toState, string performedBy)
    {
        _logger.LogInformation(
            "[ERP WORKFLOW AUDIT] [{Module}] Entity: {EntityName} ({EntityKey}) | State Transition: '{FromState}' -> '{ToState}' | Executed By: {User} | Timestamp: {Timestamp}",
            module, entityName, entityKey, fromState, toState, performedBy, DateTime.UtcNow);

        return Task.CompletedTask;
    }

    public Task LogDatabaseErrorAsync(Exception ex, string sqlContext, string correlationId)
    {
        var diagnostics = DbExceptionAnalyzer.AnalyzeException(ex);

        _logger.LogError(
            "[ERP DBA DIAGNOSTIC ERROR] CorrelationId: {CorrelationId} | Engine: {DatabaseEngine} | ErrorCode: {ErrorCode} | Severity: {Severity} | Detail: {Message} | Diagnostic: {DBADiagnostic} | SQL Context: {SqlContext}",
            correlationId, diagnostics.DatabaseEngine, diagnostics.ErrorCode, diagnostics.Severity, ex.Message, diagnostics.DBADiagnostic, sqlContext);

        return Task.CompletedTask;
    }
}
