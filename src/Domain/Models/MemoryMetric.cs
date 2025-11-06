using System;

namespace DDDExample.Domain.Models
{
    public class MemoryMetric
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public double ProcessMemoryMB { get; set; }
        public double GCMemoryMB { get; set; }
        public double CpuUsage { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ApplicationName { get; set; } = "DDDExample.API";
    }
}
