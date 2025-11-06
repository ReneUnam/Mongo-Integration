using System.Collections.Generic;
using System.Threading.Tasks;
using DDDExample.Domain.Models;

namespace DDDExample.Domain.Repositories
{
    public interface IMemoryMetricsRepository
    {
        Task AddAsync(MemoryMetric metric);
        Task<IEnumerable<MemoryMetric>> GetRecentMetricsAsync(int limit = 100);
    }
}
