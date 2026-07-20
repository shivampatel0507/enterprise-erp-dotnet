using ERP.Application.DTOs.Reporting;

namespace ERP.Application.Interfaces;

public interface IReportingService
{
    Task<IEnumerable<ExecutiveSalesAgingDto>> GetExecutiveSalesAgingReportAsync();
    Task<IEnumerable<PoCrystalDatasetDto>> GetPurchaseOrderCrystalSubreportDatasetAsync(int? vendorId = null);
    Task<string> ExportPoCrystalDatasetXmlSchemaAsync();
}
