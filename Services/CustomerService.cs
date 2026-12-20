using Microsoft.EntityFrameworkCore;
using tp_git.Models;
using tp_git.Repositories;
using tp_git.ViewModels;

namespace tp_git.Services;

public sealed class CustomerService(
    ICustomerRepository customers,
    IMembershipTypeRepository memberships) : ICustomerService
{
    public async Task<IReadOnlyList<CustomerIndexViewModel>> GetAllAsync(
        CancellationToken cancellationToken = default)
        => await customers.Query()
            .OrderBy(customer => customer.Name)
            .Select(customer => new CustomerIndexViewModel
            {
                Id = customer.Id,
                Name = customer.Name,
                Email = customer.Email,
                MembershipTypeName = customer.MembershipType!.Name,
                DiscountPercent = customer.MembershipType.DiscountPercent
            })
            .ToListAsync(cancellationToken);

    public Task<Customer?> GetByIdAsync(
        int customerId,
        CancellationToken cancellationToken = default)
        => customers.Query()
            .Include(customer => customer.MembershipType)
            .SingleOrDefaultAsync(customer => customer.Id == customerId, cancellationToken);

    public async Task<IReadOnlyList<MembershipType>> GetMembershipTypesAsync(
        CancellationToken cancellationToken = default)
        => await memberships.Query().OrderBy(type => type.Name).ToListAsync(cancellationToken);

    public async Task<Customer> AddAsync(
        Customer customer,
        CancellationToken cancellationToken = default)
    {
        await customers.AddAsync(customer, cancellationToken);
        await customers.SaveChangesAsync(cancellationToken);
        return customer;
    }

    public async Task<bool> DeleteAsync(
        int customerId,
        CancellationToken cancellationToken = default)
    {
        var customer = await customers.GetByIdAsync(customerId, cancellationToken);
        if (customer is null)
            return false;

        customers.Remove(customer);
        await customers.SaveChangesAsync(cancellationToken);
        return true;
    }
}
