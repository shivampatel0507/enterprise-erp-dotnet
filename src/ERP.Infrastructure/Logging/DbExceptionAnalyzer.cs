using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Logging;

public record DbErrorDiagnosticResult(
    string DatabaseEngine,
    string ErrorCode,
    string Severity,
    string UserFriendlyMessage,
    string DBADiagnostic
);

public static class DbExceptionAnalyzer
{
    public static DbErrorDiagnosticResult AnalyzeException(Exception ex)
    {
        // 1. Unwrap DbUpdateException if thrown by EF Core
        var innerException = ex is DbUpdateException dbUpdateEx ? dbUpdateEx.InnerException ?? ex : ex;

        // 2. Parse SQL Server 2022 Errors
        if (innerException is SqlException sqlEx)
        {
            return sqlEx.Number switch
            {
                2601 or 2627 => new DbErrorDiagnosticResult(
                    "SQL Server 2022",
                    $"SQL-{sqlEx.Number}",
                    "CRITICAL_UNIQUE_VIOLATION",
                    "A record with this unique key already exists in the system.",
                    $"[DBA NOTE] Duplicate Key Violation on Index/Constraint. SqlState: {sqlEx.State}. Procedure: {sqlEx.Procedure}. Verify natural keys or sequence generators."
                ),
                547 => new DbErrorDiagnosticResult(
                    "SQL Server 2022",
                    "SQL-547",
                    "FOREIGN_KEY_VIOLATION",
                    "The specified parent entity or related lookup record was not found.",
                    "[DBA NOTE] Foreign Key Constraint Violation. Ensure reference integrity and child records are deleted prior to parent entity purging."
                ),
                2628 or 8152 => new DbErrorDiagnosticResult(
                    "SQL Server 2022",
                    $"SQL-{sqlEx.Number}",
                    "STRING_TRUNCATION",
                    "Input text exceeds allowed column length capacity.",
                    "[DBA NOTE] String or binary data truncation error. Audit DTO validation against database max length attributes."
                ),
                1205 => new DbErrorDiagnosticResult(
                    "SQL Server 2022",
                    "SQL-1205",
                    "TRANSACTION_DEADLOCK",
                    "Transaction was chosen as deadlock victim. Retrying operation...",
                    "[DBA NOTE] Deadlock encountered. Review index access paths and ensure transaction lock escalation ordering is consistent."
                ),
                _ => new DbErrorDiagnosticResult(
                    "SQL Server 2022",
                    $"SQL-{sqlEx.Number}",
                    "DB_ERROR",
                    "Database operation encountered an execution fault.",
                    $"[DBA NOTE] Generic SQL Server Error #{sqlEx.Number}: {sqlEx.Message}"
                )
            };
        }

        // 3. Parse Oracle 19c Errors (via Reflection or Type Name matching to remain decoupled)
        if (innerException.GetType().Name.Contains("OracleException"))
        {
            var numberProperty = innerException.GetType().GetProperty("Number");
            var oracleErrorNumber = numberProperty != null ? (int)(numberProperty.GetValue(innerException) ?? 0) : 0;

            return oracleErrorNumber switch
            {
                1 => new DbErrorDiagnosticResult(
                    "Oracle 19c",
                    "ORA-00001",
                    "UNIQUE_CONSTRAINT_VIOLATED",
                    "A duplicate record violates unique constraint in Oracle database.",
                    "[DBA NOTE] ORA-00001 Unique constraint violated. Check sequence nextval or primary key constraint."
                ),
                2292 => new DbErrorDiagnosticResult(
                    "Oracle 19c",
                    "ORA-02292",
                    "INTEGRITY_CONSTRAINT_VIOLATED",
                    "Cannot delete record because dependent child records exist.",
                    "[DBA NOTE] ORA-02292 Child record found. Verify cascade delete policies or purge order."
                ),
                _ => new DbErrorDiagnosticResult(
                    "Oracle 19c",
                    $"ORA-{oracleErrorNumber:D5}",
                    "ORACLE_DB_ERROR",
                    "Oracle database execution fault occurred.",
                    $"[DBA NOTE] ORA-{oracleErrorNumber:D5}: {innerException.Message}"
                )
            };
        }

        // 4. Default Fallback
        return new DbErrorDiagnosticResult(
            "RDBMS Generic",
            "ERP_DB_500",
            "SYSTEM_FAULT",
            "An unexpected database error occurred during request execution.",
            $"[DBA NOTE] System Exception: {innerException.Message}"
        );
    }
}
