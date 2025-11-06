# Guía de Instalación: Métrica de Uso de Memoria

## Requisitos Previos
- .NET 8.0 SDK o superior
- Paquete NuGet: `Microsoft.Extensions.Hosting`
- Paquete NuGet: `Microsoft.Extensions.Logging`

## Pasos de Instalación

1. **Crear una clase de servicio** `MemoryMetricsService.cs` en `DDDExample.Application`:

   ```csharp
   using System.Diagnostics;
   using Microsoft.Extensions.Hosting;
   using Microsoft.Extensions.Logging;
   using System.Threading;
   using System.Threading.Tasks;

   namespace DDDExample.Application.Services
   {
       public class MemoryMetricsService : BackgroundService
       {
           private readonly ILogger<MemoryMetricsService> _logger;
           private readonly TimeSpan _interval = TimeSpan.FromSeconds(30);

           public MemoryMetricsService(ILogger<MemoryMetricsService> logger)
           {
               _logger = logger;
           }

           protected override async Task ExecuteAsync(CancellationToken stoppingToken)
           {
               _logger.LogInformation("Servicio de métricas de memoria iniciado");

               while (!stoppingToken.IsCancellationRequested)
               {
                   try
                   {
                       var process = Process.GetCurrentProcess();
                       var memoryMB = process.WorkingSet64 / 1024 / 1024;
                       var gcMemory = GC.GetTotalMemory(forceFullCollection: false) / 1024 / 1024;

                       _logger.LogInformation(
                           "Uso de memoria - Proceso: {ProcessMemory} MB, GC: {GCMemory} MB, Procesador: {CpuUsage}%",
                           memoryMB,
                           gcMemory);
                   }
                   catch (Exception ex)
                   {
                       _logger.LogError(ex, "Error al recolectar métricas de memoria");
                   }

                   await Task.Delay(_interval, stoppingToken);
               }
           }
       }
   }
   ```

2. **Registrar el servicio** en `Program.cs`:

   ```csharp
   // Agregar después de los otros servicios
   builder.Services.AddHostedService<MemoryMetricsService>();
   ```

## Configuración en `appsettings.json`

```json
{
  "MemoryMetrics": {
    "CollectionIntervalSeconds": 30,
    "WarningThresholdMB": 500,
    "CriticalThresholdMB": 800
  }
}
```

## Crear un endpoint de salud (opcional)

1. Crear una clase `MemoryHealthCheck.cs`:

   ```csharp
   using Microsoft.Extensions.Diagnostics.HealthChecks;
   using System.Diagnostics;

   namespace DDDExample.API.HealthChecks
   {
       public class MemoryHealthCheck : IHealthCheck
       {
           private readonly long _warningThreshold = 500 * 1024 * 1024; // 500MB
           private readonly long _errorThreshold = 800 * 1024 * 1024;   // 800MB

           public Task<HealthCheckResult> CheckHealthAsync(
               HealthCheckContext context, 
               CancellationToken cancellationToken = default)
           {
               var process = Process.GetCurrentProcess();
               var memoryUsed = process.WorkingSet64;

               var status = memoryUsed >= _errorThreshold 
                   ? HealthStatus.Unhealthy 
                   : memoryUsed >= _warningThreshold 
                       ? HealthStatus.Degraded 
                       : HealthStatus.Healthy;

               var data = new Dictionary<string, object>
               {
                   { "memory_used_mb", memoryUsed / 1024 / 1024 },
                   { "warning_threshold_mb", _warningThreshold / 1024 / 1024 },
                   { "error_threshold_mb", _errorThreshold / 1024 / 1024 }
               };

               return Task.FromResult(new HealthCheckResult(
                   status,
                   $"Uso de memoria: {memoryUsed / 1024 / 1024}MB",
                   data: data));
           }
       }
   }
   ```

2. Registrar el health check en `Program.cs`:

   ```csharp
   // Agregar con los otros servicios
   builder.Services.AddHealthChecks()
       .AddCheck<MemoryHealthCheck>("memory_health_check");

   // En el pipeline de la aplicación
   app.MapHealthChecks("/health/memory");
   ```

## Verificación

1. Inicia la aplicación
2. Verifica los logs para ver las métricas de memoria
3. Accede a `/health/memory` para ver el estado actual

## Solución de Problemas

- **Permisos insuficientes**: Asegúrate de que la aplicación tenga permisos para leer las métricas del sistema
- **Valores inesperados**: Verifica que las unidades de medida sean consistentes (bytes, KB, MB)
- **Alto uso de CPU**: El recolector de métricas está configurado para ejecutarse cada 30 segundos por defecto

## Siguientes Pasos

- Almacenar métricas históricas en una base de datos de series de tiempo
- Configurar alertas para umbrales altos de uso de memoria
- Integrar con herramientas de monitoreo como Prometheus o Application Insights

## Notas de Rendimiento

- El servicio se ejecuta en segundo plano con un intervalo configurable
- Usa `GC.GetTotalMemory(false)` para evitar pausas en la recolección de basura
- Considera aumentar el intervalo en producción para reducir la sobrecarga
