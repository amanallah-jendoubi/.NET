using Microsoft.EntityFrameworkCore;
using tp_git.Models;

namespace tp_git.Repositories;

public sealed class RentalRepository(RentalDbContext context)
    : GenericRepository<Rental, RentalDbContext>(context), IRentalRepository
{
    public async Task<IReadOnlyList<Rental>> GetByCustomerAsync(
        int customerId,
        CancellationToken cancellationToken = default)
        => await Query()
            .Where(rental => rental.CustomerId == customerId)
            .OrderByDescending(rental => rental.RentedAt)
            .ToListAsync(cancellationToken);
}
