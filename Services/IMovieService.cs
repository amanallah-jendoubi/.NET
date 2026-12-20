using tp_git.Models;
using tp_git.ViewModels;

namespace tp_git.Services;

public interface IMovieService
{
    Task<IReadOnlyList<Movie>> GetMoviesByGenreAsync(
        int genreId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Movie>> GetMoviesSortedAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Movie>> GetMoviesByGenreIdAsync(
        int genreId,
        CancellationToken cancellationToken = default);
    Task<PagedResult<MovieListItemVm>> GetAvailableMoviesByGenreAsync(
        int genreId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<PagedResult<MovieListItemVm>> GetMovieListAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GenreMovieCountVm>> GetMovieCountByGenreAsync(
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MovieListItemVm>> SearchAsync(
        string? keyword,
        int? genreId,
        bool onlyAvailable,
        CancellationToken cancellationToken = default);
    Task<bool> CanDeleteGenreAsync(int genreId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MovieRentalCountVm>> GetMostRentedMoviesAsync(
        int top,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MovieListItemVm>> GetNeverRentedMoviesAsync(
        CancellationToken cancellationToken = default);
    Task<double> GetAverageRentalsPerCustomerAsync(CancellationToken cancellationToken = default);
    Task<Movie?> GetMovieAsync(int movieId, CancellationToken cancellationToken = default);
    Task AddMovieAsync(Movie movie, CancellationToken cancellationToken = default);
    Task<bool> UpdateMovieAsync(Movie movie, CancellationToken cancellationToken = default);
    Task DeleteMovieAsync(int movieId, CancellationToken cancellationToken = default);
}
