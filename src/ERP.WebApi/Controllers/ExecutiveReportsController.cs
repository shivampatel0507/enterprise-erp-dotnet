using ERP.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ERP.WebApi.Controllers;

[ApiController]
[Route("api/reporting/[controller]")]
[Produces("application/json")]
public class ExecutiveReportsController : ControllerBase
{
    private readonly IReportingService _reportingService;

    public ExecutiveReportsController(IReportingService reportingService)
    {
        _reportingService = reportingService;
    }

    /// <summary>
    /// Executive Sales Performance & AR Aging Crosstab Data Source
    /// Formatted specifically for Crystal Reports Matrix / Dashboard
    /// </summary>
    [HttpGet("sales-aging-crosstab")]
    public async Task<IActionResult> GetExecutiveSalesAgingReport()
    {
        var data = await _reportingService.GetExecutiveSalesAgingReportAsync();
        return Ok(data);
    }

    /// <summary>
    /// Crystal Reports Dataset Provider for Purchase Order & Subreports
    /// Provides Master PO + Line Items Subreport + GRN Subreport + AP 3-Way Match Subreport
    /// </summary>
    [HttpGet("crystal-po-subreport-dataset")]
    public async Task<IActionResult> GetPoCrystalSubreportDataset([FromQuery] int? vendorId)
    {
        var data = await _reportingService.GetPurchaseOrderCrystalSubreportDatasetAsync(vendorId);
        return Ok(data);
    }

    /// <summary>
    /// Exports Crystal Reports XSD / XML Data Stream Schema for Report Designer Runtime
    /// </summary>
    [HttpGet("crystal-po-schema/xml")]
    [Produces("application/xml")]
    public async Task<IActionResult> ExportCrystalXmlSchema()
    {
        var xmlPayload = await _reportingService.ExportPoCrystalDatasetXmlSchemaAsync();
        return Content(xmlPayload, "application/xml");
    }
}
