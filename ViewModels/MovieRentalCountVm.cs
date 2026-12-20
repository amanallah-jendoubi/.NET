namespace tp_git.ViewModels;

public sealed class MovieRentalCountVm
{
    public int MovieId { get; set; }
    public string MovieName { get; set; } = string.Empty;
    public int RentalCount { get; set; }
}
