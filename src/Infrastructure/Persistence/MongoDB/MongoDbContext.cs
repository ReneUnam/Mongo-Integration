using DDDExample.Domain.Entities;
using DDDExample.Infrastructure.Persistence.MongoDB.Migrations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using System.Threading.Tasks;

namespace DDDExample.Infrastructure.Persistence.MongoDB;

public class MongoDbContext
{
    public IMongoDatabase Database { get; }
    private readonly ILogger<MongoMigrationRunner>? _logger;

    public MongoDbContext(IOptions<MongoDbSettings> settings)
        : this(settings, null)
    {
    }

    public MongoDbContext(
        IOptions<MongoDbSettings> settings,
        ILogger<MongoMigrationRunner>? logger)
    {
        var client = new MongoClient(settings.Value.ConnectionString);
        Database = client.GetDatabase(settings.Value.DatabaseName);
        _logger = logger;
        
        if (_logger != null)
        {
            var migrationRunner = new MongoMigrationRunner(Database, _logger);
            migrationRunner.RunMigrations().GetAwaiter().GetResult();
        }
    }

    public IMongoCollection<Category> Categories => Database.GetCollection<Category>("Categories");
}

public class MongoDbSettings
{
    public string ConnectionString { get; set; } = null!;
    public string DatabaseName { get; set; } = null!;
}
