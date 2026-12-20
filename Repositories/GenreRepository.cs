using tp_git.Models;

namespace tp_git.Repositories;

public sealed class GenreRepository(ApplicationDbContext context)
    : GenericRepository<Genre, ApplicationDbContext>(context), IGenreRepository
{
}
