using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using DDDExample.Domain.Models;
using System.Diagnostics;

namespace DDDExample.API.HealthChecks
{
    public class MemoryHealthCheck : IHealthCheck
    {
        private readonly MemoryMetricsSettings _settings;

        public MemoryHealthCheck(IOptions<MemoryMetricsSettings> settings)
        {
            _settings = settings.Value;
        }

        public Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context, 
            CancellationToken cancellationToken = default)
        {
            try
            {
                var process = Process.GetCurrentProcess();
                var memoryUsed = process.WorkingSet64;
                var memoryUsedMB = memoryUsed / 1024 / 1024;

                var status = memoryUsedMB >= _settings.CriticalThresholdMB 
                    ? HealthStatus.Unhealthy 
                    : memoryUsedMB >= _settings.WarningThresholdMB 
                        ? HealthStatus.Degraded 
                        : HealthStatus.Healthy;

                var data = new Dictionary<string, object>
                {
                    { "memory_used_mb", memoryUsedMB },
                    { "warning_threshold_mb", _settings.WarningThresholdMB },
                    { "critical_threshold_mb", _settings.CriticalThresholdMB },
                    { "timestamp", DateTime.UtcNow.ToString("o") }
                };

                return Task.FromResult(new HealthCheckResult(
                    status,
                    $"Uso de memoria: {memoryUsedMB}MB de {_settings.CriticalThresholdMB}MB permitidos",
                    data: data));
            }
            catch (Exception ex)
            {
                return Task.FromResult(
                    new HealthCheckResult(
                        context.Registration.FailureStatus, 
                        "Error al verificar el estado de la memoria", 
                        ex));
            }
        }
    }
}
