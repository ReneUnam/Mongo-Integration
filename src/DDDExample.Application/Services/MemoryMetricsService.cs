using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DDDExample.Domain.Models;
using DDDExample.Domain.Repositories;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DDDExample.Application.Services
{
    public class MemoryMetricsService : BackgroundService
    {
        private readonly ILogger<MemoryMetricsService> _logger;
        private readonly MemoryMetricsSettings _settings;
        private readonly IMemoryMetricsRepository _metricsRepository;

        public MemoryMetricsService(
            ILogger<MemoryMetricsService> logger,
            IOptions<MemoryMetricsSettings> settings,
            IMemoryMetricsRepository metricsRepository)
        {
            _logger = logger;
            _settings = settings.Value;
            _metricsRepository = metricsRepository;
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
                    var cpuUsage = await GetCpuUsage();

                    var status = memoryMB >= _settings.CriticalThresholdMB 
                        ? "Critical" 
                        : memoryMB >= _settings.WarningThresholdMB 
                            ? "Warning" 
                            : "Normal";

                    _logger.LogInformation(
                        "Uso de memoria - Proceso: {ProcessMemory} MB, GC: {GCMemory} MB, CPU: {CpuUsage}%, Status: {Status}",
                        memoryMB,
                        gcMemory,
                        cpuUsage,
                        status);

                    // Guardar métricas en MongoDB
                    await _metricsRepository.AddAsync(new MemoryMetric
                    {
                        ProcessMemoryMB = memoryMB,
                        GCMemoryMB = gcMemory,
                        CpuUsage = cpuUsage,
                        Status = status
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al recolectar métricas de memoria");
                }

                await Task.Delay(TimeSpan.FromSeconds(_settings.CollectionIntervalSeconds), stoppingToken);
            }
        }

        private async Task<double> GetCpuUsage()
        {
            var startTime = DateTime.UtcNow;
            var startCpuUsage = Process.GetCurrentProcess().TotalProcessorTime;
            
            await Task.Delay(500); // Espera para medir el uso de CPU
            
            var endTime = DateTime.UtcNow;
            var endCpuUsage = Process.GetCurrentProcess().TotalProcessorTime;
            
            var cpuUsedMs = (endCpuUsage - startCpuUsage).TotalMilliseconds;
            var totalMsPassed = (endTime - startTime).TotalMilliseconds;
            var cpuUsageTotal = cpuUsedMs / (Environment.ProcessorCount * totalMsPassed);
            
            return Math.Round(cpuUsageTotal * 100, 2);
        }
    }
}
