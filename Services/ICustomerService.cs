using tp_git.Models;
using tp_git.ViewModels;

namespace tp_git.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerIndexViewModel>> GetAllAsync(
        CancellationToken cancellationToken = default);
    Task<Customer?> GetByIdAsync(int customerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MembershipType>> GetMembershipTypesAsync(
        CancellationToken cancellationToken = default);
    Task<Customer> AddAsync(Customer customer, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int customerId, CancellationToken cancellationToken = default);
}
