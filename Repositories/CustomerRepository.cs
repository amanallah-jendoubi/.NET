using tp_git.Models;

namespace tp_git.Repositories;

public sealed class CustomerRepository(RentalDbContext context)
    : GenericRepository<Customer, RentalDbContext>(context), ICustomerRepository
{
}
