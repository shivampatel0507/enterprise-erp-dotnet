using System.Text;
using System.Xml.Serialization;
using ERP.Application.DTOs.Reporting;
using ERP.Application.Interfaces;

namespace ERP.Application.Services;

public class ReportingService : IReportingService
{
    private readonly IDbReportingProvider _dbReportingProvider;

    public ReportingService(IDbReportingProvider dbReportingProvider)
    {
        _dbReportingProvider = dbReportingProvider;
    }

    public async Task<IEnumerable<ExecutiveSalesAgingDto>> GetExecutiveSalesAgingReportAsync()
    {
        return await _dbReportingProvider.ExecuteExecutiveSalesAgingQueryAsync();
    }

    public async Task<IEnumerable<PoCrystalDatasetDto>> GetPurchaseOrderCrystalSubreportDatasetAsync(int? vendorId = null)
    {
        return await _dbReportingProvider.ExecutePurchaseOrderCrystalDatasetQueryAsync(vendorId);
    }

    public async Task<string> ExportPoCrystalDatasetXmlSchemaAsync()
    {
        var dataset = await GetPurchaseOrderCrystalSubreportDatasetAsync();
        var serializer = new XmlSerializer(typeof(List<PoCrystalDatasetDto>));
        
        using var stringWriter = new StringWriter();
        serializer.Serialize(stringWriter, dataset.ToList());
        return stringWriter.ToString();
    }
}

public interface IDbReportingProvider
{
    Task<IEnumerable<ExecutiveSalesAgingDto>> ExecuteExecutiveSalesAgingQueryAsync();
    Task<IEnumerable<PoCrystalDatasetDto>> ExecutePurchaseOrderCrystalDatasetQueryAsync(int? vendorId);
}
