using tp_git.Models;

namespace tp_git.Services;

public interface IGenreService
{
    Task<IReadOnlyList<Genre>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Genre?> GetByIdAsync(int genreId, CancellationToken cancellationToken = default);
    Task AddAsync(Genre genre, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int genreId, CancellationToken cancellationToken = default);
}
