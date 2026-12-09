using Microsoft.EntityFrameworkCore;
using tp_git.Models;

namespace tp_git.Services;

public sealed record RentalResult(bool Succeeded, string Message);

public class RentalService(
    ApplicationDbContext catalogDb,
    RentalDbContext rentalDb,
    ILogger<RentalService> logger)
{
    public async Task<RentalResult> RentAsync(
        int movieId,
        int customerId,
        CancellationToken cancellationToken = default)
    {
        if (!await rentalDb.Customers.AnyAsync(customer => customer.Id == customerId, cancellationToken))
            return new RentalResult(false, "Le client sélectionné n'existe pas.");

        var movie = await catalogDb.Movies
            .SingleOrDefaultAsync(candidate => candidate.Id == movieId, cancellationToken);
        if (movie is null)
            return new RentalResult(false, "Le film demandé n'existe pas.");
        if (!movie.IsAvailable)
            return new RentalResult(false, "Ce film n'est plus disponible.");

        movie.IsAvailable = false;
        try
        {
            await catalogDb.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RentalResult(false, "Le film vient d'être loué par un autre client.");
        }

        var rentedRowVersion = movie.RowVersion;
        rentalDb.Rentals.Add(new Rental
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        });

        try
        {
            await rentalDb.SaveChangesAsync(cancellationToken);
            return new RentalResult(true, "Le film a été loué.");
        }
        catch (DbUpdateException exception)
        {
            var restored = await catalogDb.Movies
                .Where(candidate =>
                    candidate.Id == movieId &&
                    !candidate.IsAvailable &&
                    candidate.RowVersion == rentedRowVersion)
                .ExecuteUpdateAsync(
                    updates => updates.SetProperty(candidate => candidate.IsAvailable, true),
                    cancellationToken);

            if (restored != 1)
            {
                logger.LogCritical(
                    exception,
                    "Rental creation failed for movie {MovieId}, and availability compensation failed.",
                    movieId);
                return new RentalResult(
                    false,
                    "La location a échoué et la disponibilité du film n'a pas pu être rétablie. Contactez un administrateur.");
            }

            logger.LogError(exception, "Rental creation failed for movie {MovieId}.", movieId);
            return new RentalResult(
                false,
                "La location n'a pas pu être enregistrée. Le film a été remis disponible.");
        }
    }
}
