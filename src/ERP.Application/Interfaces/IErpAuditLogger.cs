namespace ERP.Application.Interfaces;

public interface IErpAuditLogger
{
    Task LogWorkflowEventAsync(string module, string entityName, string entityKey, string fromState, string toState, string performedBy);
    Task LogDatabaseErrorAsync(Exception ex, string sqlContext, string correlationId);
}
