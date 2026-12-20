using tp_git.Models;

namespace tp_git.Repositories;

public interface IRentalRepository : IGenericRepository<Rental>
{
    Task<IReadOnlyList<Rental>> GetByCustomerAsync(
        int customerId,
        CancellationToken cancellationToken = default);
}
