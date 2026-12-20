using tp_git.Models;
using tp_git.ViewModels;

namespace tp_git.Services;

public interface IRentalService
{
    Task<RentalResult> RentAsync(
        int movieId,
        int customerId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryAsync(
        int customerId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RentalHistoryItemVm>> GetLastRentalsAsync(
        int customerId,
        int count,
        CancellationToken cancellationToken = default);
    Task<RentalHistoryItemVm?> GetRentalDetailsAsync(
        int rentalId,
        int customerId,
        CancellationToken cancellationToken = default);
}
