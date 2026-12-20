using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace tp_git.Repositories;

public class GenericRepository<T, TContext>(TContext context) : IGenericRepository<T>
    where T : class
    where TContext : DbContext
{
    protected TContext Context { get; } = context;
    protected DbSet<T> Set { get; } = context.Set<T>();

    public IQueryable<T> Query() => Set.AsNoTracking();

    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        => await Query().ToListAsync(cancellationToken);

    public async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default)
        => await Set.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<T>> FindAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken = default)
        => await Query().Where(predicate).ToListAsync(cancellationToken);

    public async Task AddAsync(T entity, CancellationToken cancellationToken = default)
        => await Set.AddAsync(entity, cancellationToken);

    public void Update(T entity) => Set.Update(entity);

    public void Remove(T entity) => Set.Remove(entity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => Context.SaveChangesAsync(cancellationToken);
}
