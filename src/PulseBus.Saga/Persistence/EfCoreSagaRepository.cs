using PulseBus.Saga.Abstractions;

namespace PulseBus.Saga.Persistence;

/// <summary>Entity Framework Core implementation of <see cref="ISagaRepository"/>, backed by <see cref="SagaDbContext"/>.</summary>
public class EfCoreSagaRepository : ISagaRepository
{
    private readonly SagaDbContext _db;

    /// <summary>Creates the repository.</summary>
    /// <param name="db">The saga database context.</param>
    public EfCoreSagaRepository(SagaDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<ISagaState?> GetAsync(Guid id, Type stateType, CancellationToken ct)
    {
        return await _db.SagaStates.FindAsync(new object[] { id }, ct);
    }

    /// <inheritdoc />
    public async Task SaveAsync(ISagaState state, CancellationToken ct)
    {
        var entity = (SagaStateEntity)state;

        _db.SagaStates.Update(entity);
        await _db.SaveChangesAsync(ct);
    }
}
