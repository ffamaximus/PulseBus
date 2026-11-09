using Microsoft.EntityFrameworkCore;
using PulseBus.Outbox.Abstractions;

namespace PulseBus.Outbox.EFCore;

/// <summary>Entity Framework Core implementation of <see cref="IOutboxStore"/>.</summary>
/// <param name="db">The outbox database context.</param>
public class EfCoreOutboxStore(OutboxDbContext db) : IOutboxStore
{
	/// <inheritdoc />
	public async Task AddAsync(IOutboxMessage message, CancellationToken ct)
	{
		db.OutboxMessages.Add((OutboxMessageEntity)message);
		await db.SaveChangesAsync(ct);
	}

	/// <inheritdoc />
	public async Task<IReadOnlyList<IOutboxMessage>> GetPendingAsync(int max, CancellationToken ct)
	{
		return await db.OutboxMessages
			.Where(x => x.ProcessedAt == null)
			.OrderBy(x => x.CreatedAt)
			.Take(max)
			.ToListAsync(ct);
	}

	/// <inheritdoc />
	public async Task MarkAsProcessedAsync(Guid id, CancellationToken ct)
	{
		var msg = await db.OutboxMessages.FindAsync(new object[] { id }, ct);
		if (msg != null)
		{
			msg.ProcessedAt = DateTime.UtcNow;
			await db.SaveChangesAsync(ct);
		}
	}
}