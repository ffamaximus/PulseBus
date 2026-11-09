using Microsoft.EntityFrameworkCore;

namespace PulseBus.Outbox.EFCore;

/// <summary>Entity Framework Core context that stores the outbox messages.</summary>
/// <param name="options">Context options (provider, connection string...).</param>
public class OutboxDbContext(DbContextOptions<OutboxDbContext> options) : DbContext(options)
{
	/// <summary>Outbox messages table.</summary>
	public DbSet<OutboxMessageEntity> OutboxMessages => Set<OutboxMessageEntity>();
}