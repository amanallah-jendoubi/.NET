using Microsoft.EntityFrameworkCore;
using tp_git.Models;
using tp_git.Repositories;

namespace tp_git.Services;

public sealed class GenreService(
    IGenreRepository genres,
    IMovieRepository movies) : IGenreService
{
    public async Task<IReadOnlyList<Genre>> GetAllAsync(
        CancellationToken cancellationToken = default)
        => await genres.Query().OrderBy(genre => genre.Name).ToListAsync(cancellationToken);

    public Task<Genre?> GetByIdAsync(
        int genreId,
        CancellationToken cancellationToken = default)
        => genres.GetByIdAsync(genreId, cancellationToken);

    public async Task AddAsync(Genre genre, CancellationToken cancellationToken = default)
    {
        await genres.AddAsync(genre, cancellationToken);
        await genres.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(int genreId, CancellationToken cancellationToken = default)
    {
        if (await movies.Query().AnyAsync(movie => movie.GenreId == genreId, cancellationToken))
            return false;

        var genre = await genres.GetByIdAsync(genreId, cancellationToken);
        if (genre is null)
            return false;

        genres.Remove(genre);
        await genres.SaveChangesAsync(cancellationToken);
        return true;
    }
}
