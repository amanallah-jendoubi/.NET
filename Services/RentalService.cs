using Microsoft.EntityFrameworkCore;
using tp_git.Models;
using tp_git.Repositories;
using tp_git.ViewModels;

namespace tp_git.Services;

public sealed record RentalResult(bool Succeeded, string Message);

public sealed class RentalService(
    IMovieRepository movies,
    ICustomerRepository customers,
    IRentalRepository rentals,
    ILogger<RentalService> logger) : IRentalService
{
    public async Task<RentalResult> RentAsync(
        int movieId,
        int customerId,
        CancellationToken cancellationToken = default)
    {
        if (await customers.GetByIdAsync(customerId, cancellationToken) is null)
            return new RentalResult(false, "Le client associé à ce compte n'existe pas.");

        var movie = await movies.GetByIdAsync(movieId, cancellationToken);
        if (movie is null)
            return new RentalResult(false, "Le film demandé n'existe pas.");
        if (!movie.IsAvailable)
            return new RentalResult(false, "Ce film n'est plus disponible.");

        movie.IsAvailable = false;
        try
        {
            await movies.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RentalResult(false, "Le film vient d'être loué par un autre client.");
        }

        var rentedRowVersion = movie.RowVersion;
        await rentals.AddAsync(new Rental
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        }, cancellationToken);

        try
        {
            await rentals.SaveChangesAsync(cancellationToken);
            return new RentalResult(true, "Le film a été loué.");
        }
        catch (DbUpdateException exception)
        {
            var restored = await TryRestoreAvailabilityAsync(
                movieId, rentedRowVersion, exception);
            return restored
                ? new RentalResult(false, "La location n'a pas pu être enregistrée. Le film a été remis disponible.")
                : new RentalResult(false, "La location a échoué et le film n'a pas pu être remis disponible. Contactez un administrateur.");
        }
        catch (OperationCanceledException)
        {
            await TryRestoreAvailabilityAsync(movieId, rentedRowVersion, null);
            throw;
        }
    }

    public async Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryAsync(
        int customerId,
        CancellationToken cancellationToken = default)
    {
        var rentalRows = await rentals.GetByCustomerAsync(customerId, cancellationToken);
        return await MapRentalsAsync(rentalRows, cancellationToken);
    }

    public async Task<IReadOnlyList<RentalHistoryItemVm>> GetLastRentalsAsync(
        int customerId,
        int count,
        CancellationToken cancellationToken = default)
    {
        count = Math.Clamp(count, 1, 100);
        var latest = await rentals.Query()
            .Where(rental => rental.CustomerId == customerId)
            .OrderByDescending(rental => rental.RentedAt)
            .Take(count)
            .ToListAsync(cancellationToken);
        return await MapRentalsAsync(latest, cancellationToken);
    }

    public async Task<RentalHistoryItemVm?> GetRentalDetailsAsync(
        int rentalId,
        int customerId,
        CancellationToken cancellationToken = default)
    {
        var rental = await rentals.Query()
            .SingleOrDefaultAsync(
                item => item.Id == rentalId && item.CustomerId == customerId,
                cancellationToken);
        if (rental is null)
            return null;

        var movie = await movies.Query()
            .Where(item => item.Id == rental.MovieId)
            .Select(item => new { item.Id, item.Name })
            .SingleOrDefaultAsync(cancellationToken);
        if (movie is null)
            return null;

        return new RentalHistoryItemVm
        {
            Id = rental.Id,
            MovieId = movie.Id,
            MovieName = movie.Name,
            RentedAt = rental.RentedAt
        };
    }

    private async Task<IReadOnlyList<RentalHistoryItemVm>> MapRentalsAsync(
        IReadOnlyList<Rental> rentalRows,
        CancellationToken cancellationToken)
    {
        if (rentalRows.Count == 0)
            return [];

        var movieIds = rentalRows.Select(rental => rental.MovieId).Distinct().ToArray();
        var titles = await movies.Query()
            .Where(movie => movieIds.Contains(movie.Id))
            .Select(movie => new { movie.Id, movie.Name })
            .ToDictionaryAsync(movie => movie.Id, movie => movie.Name, cancellationToken);

        return rentalRows
            .Where(rental => titles.ContainsKey(rental.MovieId))
            .Select(rental => new RentalHistoryItemVm
            {
                Id = rental.Id,
                MovieId = rental.MovieId,
                MovieName = titles[rental.MovieId],
                RentedAt = rental.RentedAt
            })
            .ToList();
    }

    private async Task<bool> TryRestoreAvailabilityAsync(
        int movieId,
        byte[] expectedRowVersion,
        DbUpdateException? originalException)
    {
        try
        {
            var restored = await movies.RestoreAvailabilityAsync(
                movieId, expectedRowVersion, CancellationToken.None);
            if (restored == 1)
                return true;

            logger.LogCritical(originalException,
                "Could not restore availability after a failed rental for movie {MovieId}.",
                movieId);
            return false;
        }
        catch (DbUpdateException compensationException)
        {
            logger.LogCritical(compensationException,
                "Availability compensation failed after a rental error for movie {MovieId}.",
                movieId);
            return false;
        }
    }
}
