using ERP.Application.Interfaces;
using ERP.Application.Services;
using ERP.Infrastructure.Logging;
using ERP.Infrastructure.Persistence;
using ERP.Infrastructure.Reporting;
using ERP.Infrastructure.Repositories;
using ERP.WebApi.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add Controllers and API Explorers
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Enterprise Modular ERP Backend & Reporting API",
        Version = "v1",
        Description = "Demonstrating Clean Architecture, O2C & P2P Workflows, Dual DB Compatibility (SQL Server / Oracle), Crystal Reports Integration, and DBA Diagnostics Exception Handling."
    });
});

// Configure Database Connection (SQL Server 2022 by Default, customizable for Oracle)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Server=(localdb)\\mssqllocaldb;Database=EnterpriseERPDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

builder.Services.AddDbContext<ErpDbContext>(options =>
    options.UseSqlServer(connectionString, b => b.MigrationsAssembly("ERP.Infrastructure")));

// Register Scoped Repositories & Services
builder.Services.AddScoped<ISalesOrderRepository, SalesOrderRepository>();
builder.Services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();
builder.Services.AddScoped<IDbReportingProvider, DbReportingProvider>();

// Factory Registrations for Scoped Services
builder.Services.AddScoped<Func<ISalesOrderRepository>>(provider => () => provider.GetRequiredService<ISalesOrderRepository>());
builder.Services.AddScoped<Func<IPurchaseOrderRepository>>(provider => () => provider.GetRequiredService<IPurchaseOrderRepository>());

builder.Services.AddScoped<ISalesOrderService, SalesOrderService>();
builder.Services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
builder.Services.AddScoped<IReportingService, ReportingService>();
builder.Services.AddSingleton<IErpAuditLogger, ErpAuditLogger>();

var app = builder.Build();

// Configure Middleware Pipeline
app.UseMiddleware<ErpErrorLoggingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Enterprise ERP API v1");
    });
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
