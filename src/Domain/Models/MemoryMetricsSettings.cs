namespace DDDExample.Domain.Models
{
    public class MemoryMetricsSettings
    {
        public int CollectionIntervalSeconds { get; set; } = 30;
        public int WarningThresholdMB { get; set; } = 500;
        public int CriticalThresholdMB { get; set; } = 800;
    }
}
