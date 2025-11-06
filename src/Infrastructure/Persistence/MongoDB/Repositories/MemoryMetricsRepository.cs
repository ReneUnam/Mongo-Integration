using System.Collections.Generic;
using System.Threading.Tasks;
using DDDExample.Domain.Models;
using DDDExample.Domain.Repositories;
using MongoDB.Driver;
using DDDExample.Infrastructure.Persistence.MongoDB;

namespace DDDExample.Infrastructure.Persistence.MongoDB.Repositories
{
    public class MemoryMetricsRepository : IMemoryMetricsRepository
    {
        private readonly IMongoCollection<MemoryMetric> _metricsCollection;

        public MemoryMetricsRepository(MongoDbContext dbContext)
        {
            _metricsCollection = dbContext.Database.GetCollection<MemoryMetric>("memory_metrics");
        }

        public async Task AddAsync(MemoryMetric metric)
        {
            await _metricsCollection.InsertOneAsync(metric);
        }

        public async Task<IEnumerable<MemoryMetric>> GetRecentMetricsAsync(int limit = 100)
        {
            return await _metricsCollection
                .Find(_ => true)
                .SortByDescending(m => m.Timestamp)
                .Limit(limit)
                .ToListAsync();
        }
    }
}
