namespace tp_git.ViewModels;

public sealed class RentalHistoryItemVm
{
    public int Id { get; set; }
    public int MovieId { get; set; }
    public string MovieName { get; set; } = string.Empty;
    public DateTime RentedAt { get; set; }
}
