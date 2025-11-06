using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DDDExample.Domain.Entities;
using DDDExample.Domain.Models;
using DDDExample.Domain.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace DDDExample.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MetricsController : ControllerBase
    {
        private readonly IResponseTimeLogRepository _logRepository;
        private readonly IMemoryMetricsRepository _memoryMetricsRepository;
        private readonly IOptions<MemoryMetricsSettings> _memorySettings;

        public MetricsController(
            IResponseTimeLogRepository logRepository,
            IMemoryMetricsRepository memoryMetricsRepository,
            IOptions<MemoryMetricsSettings> memorySettings)
        {
            _logRepository = logRepository;
            _memoryMetricsRepository = memoryMetricsRepository;
            _memorySettings = memorySettings;
        }

        /// <summary>
        /// Get response time logs with optional filtering
        /// </summary>
        [HttpGet("response-times")]
        public async Task<ActionResult<IEnumerable<ResponseTimeLog>>> GetResponseTimes(
            [FromQuery] string path = null,
            [FromQuery] string method = null,
            [FromQuery] int? minDurationMs = null,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] int limit = 100)
        {
            var logs = await _logRepository.GetLogsAsync(
                path,
                method,
                minDurationMs,
                startDate,
                endDate,
                Math.Min(limit, 1000));

            return Ok(logs);
        }

        /// <summary>
        /// Get response time statistics
        /// </summary>
        [HttpGet("response-times/stats")]
        public async Task<ActionResult<object>> GetResponseTimeStats(
            [FromQuery] string path = null,
            [FromQuery] string method = null,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            var logs = await _logRepository.GetLogsAsync(
                path,
                method,
                null,
                startDate,
                endDate,
                10000);

            if (logs == null || !logs.Any())
                return Ok(new { count = 0 });

            var durations = logs.Select(x => x.DurationMs).ToList();
            
            return Ok(new
            {
                count = durations.Count,
                average = durations.Average(),
                min = durations.Min(),
                max = durations.Max(),
                p50 = CalculatePercentile(durations, 0.5),
                p90 = CalculatePercentile(durations, 0.9),
                p95 = CalculatePercentile(durations, 0.95),
                p99 = CalculatePercentile(durations, 0.99)
            });
        }

        private static double CalculatePercentile(List<long> sequence, double percentile)
        {
            sequence.Sort();
            int N = sequence.Count;
            double n = (N - 1) * percentile + 1;
            
            if (n == 1d) return sequence[0];
            if (n == N) return sequence[N - 1];
            
            int k = (int)n;
            double d = n - k;
            return sequence[k - 1] + d * (sequence[k] - sequence[k - 1]);
        }

        /// <summary>
        /// Get memory metrics with optional filtering
        /// </summary>
        [HttpGet("memory")]
        public async Task<ActionResult<IEnumerable<MemoryMetric>>> GetMemoryMetrics(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] string status = null,
            [FromQuery] int limit = 100)
        {
            var metrics = await _memoryMetricsRepository.GetRecentMetricsAsync(limit);
            
            // Aplicar filtros
            if (startDate.HasValue)
                metrics = metrics.Where(m => m.Timestamp >= startDate.Value);
                
            if (endDate.HasValue)
                metrics = metrics.Where(m => m.Timestamp <= endDate.Value);
                
            if (!string.IsNullOrEmpty(status))
                metrics = metrics.Where(m => m.Status.Equals(status, StringComparison.OrdinalIgnoreCase));
            
            return Ok(metrics);
        }

        /// <summary>
        /// Get memory usage statistics
        /// </summary>
        [HttpGet("memory/stats")]
        public async Task<ActionResult<object>> GetMemoryStats(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            var metrics = (await _memoryMetricsRepository.GetRecentMetricsAsync(1000)).AsQueryable();
            
            if (startDate.HasValue)
                metrics = metrics.Where(m => m.Timestamp >= startDate.Value);
                
            if (endDate.HasValue)
                metrics = metrics.Where(m => m.Timestamp <= endDate.Value);
            
            var memoryMetrics = metrics.ToList();
            
            if (!memoryMetrics.Any())
                return Ok(new { count = 0 });
                
            var processMemory = memoryMetrics.Select(x => x.ProcessMemoryMB).ToList();
            var gcMemory = memoryMetrics.Select(x => x.GCMemoryMB).ToList();
            var cpuUsage = memoryMetrics.Select(x => x.CpuUsage).ToList();
            
            return Ok(new
            {
                count = memoryMetrics.Count,
                processMemory = new {
                    average = processMemory.Average(),
                    min = processMemory.Min(),
                    max = processMemory.Max(),
                    warningThreshold = _memorySettings.Value.WarningThresholdMB,
                    criticalThreshold = _memorySettings.Value.CriticalThresholdMB
                },
                gcMemory = new {
                    average = gcMemory.Average(),
                    min = gcMemory.Min(),
                    max = gcMemory.Max()
                },
                cpuUsage = new {
                    average = cpuUsage.Average(),
                    min = cpuUsage.Min(),
                    max = cpuUsage.Max()
                },
                statusCounts = memoryMetrics
                    .GroupBy(m => m.Status)
                    .ToDictionary(g => g.Key, g => g.Count())
            });
        }
    }
}
