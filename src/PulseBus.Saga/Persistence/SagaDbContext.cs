using Microsoft.EntityFrameworkCore;

namespace PulseBus.Saga.Persistence;

/// <summary>Entity Framework Core context that stores the saga states.</summary>
/// <param name="options">Context options (provider, connection string...).</param>
public class SagaDbContext(DbContextOptions<SagaDbContext> options) : DbContext(options)
{
    /// <summary>Saga states table.</summary>
    public DbSet<SagaStateEntity> SagaStates => Set<SagaStateEntity>();
}
