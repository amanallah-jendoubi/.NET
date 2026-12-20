using tp_git.Models;

namespace tp_git.Repositories;

public sealed class MembershipTypeRepository(RentalDbContext context)
    : GenericRepository<MembershipType, RentalDbContext>(context), IMembershipTypeRepository
{
}
