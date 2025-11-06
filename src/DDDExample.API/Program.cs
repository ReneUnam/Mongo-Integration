using DDDExample.Application.Interfaces;
using DDDExample.Application.Mappings;
using DDDExample.Application.Services;
using DDDExample.Infrastructure;
using DDDExample.Infrastructure.Persistence.SqlServer;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using DDDExample.Middleware;
using DDDExample.Infrastructure.Persistence.MongoDB;
using DDDExample.Infrastructure.Repositories.MongoDB;
using DDDExample.Domain.Repositories;
using DDDExample.Domain.Models;
using DDDExample.Application.Services;
using DDDExample.API.HealthChecks;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);


var mongoDbSettings = builder.Configuration.GetSection("MongoDBSettings").Get<MongoDbSettings>();
if (string.IsNullOrEmpty(mongoDbSettings?.ConnectionString))
{
    throw new InvalidOperationException("MongoDB connection string is not configured. Please check your appsettings.json file.");
}
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDBSettings"));

// Repositorios de MongoDB
builder.Services.AddSingleton<IResponseTimeLogRepository, MongoResponseTimeLogRepository>();
builder.Services.AddSingleton<IMemoryMetricsRepository, DDDExample.Infrastructure.Persistence.MongoDB.Repositories.MemoryMetricsRepository>();

builder.Services.AddResponseTimeMiddleware(options =>
{
    options.ThresholdMs = 500; 
    options.LogSlowRequests = true;
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "DDD Example API",
        Version = "v1",
        Description = "A clean architecture example with DDD"
    });
    
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

builder.Services.AddAutoMapper(typeof(MappingProfile));

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();

// Configuración de métricas de memoria
builder.Services.Configure<MemoryMetricsSettings>(
    builder.Configuration.GetSection("MemoryMetrics"));

// Registrar el servicio de métricas
builder.Services.AddHostedService<MemoryMetricsService>();

// Configurar health checks
builder.Services.AddHealthChecks()
    .AddCheck<MemoryHealthCheck>("memory_health");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        
        if (context.Database.GetPendingMigrations().Any())
        {
            Console.WriteLine("Aplicando migraciones pendientes...");
            context.Database.Migrate();
            Console.WriteLine("Migraciones aplicadas exitosamente.");
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Ocurrió un error al aplicar las migraciones.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "DDD Example API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();

app.UseResponseTimeMiddleware();

app.UseRouting();

app.UseAuthorization();

app.MapControllers();

// Mapear el endpoint de health check
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = System.Text.Json.JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                data = e.Value.Data
            })
        });
        await context.Response.WriteAsync(result);
    }
});

// Endpoint específico para métricas de memoria
app.MapHealthChecks("/health/memory", new HealthCheckOptions
{
    Predicate = check => check.Name == "memory_health"
});

app.Run();
