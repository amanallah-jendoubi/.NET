using System.ComponentModel.DataAnnotations;

namespace tp_git.ViewModels;

public class MovieReviewInputModel
{
    public int MovieId { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100)]
    public string ReviewerName { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "La note doit être comprise entre 1 et 5.")]
    public int Rating { get; set; } = 5;

    [StringLength(2000)]
    public string? Comment { get; set; }

    [StringLength(200)]
    public string? Tags { get; set; }

    public bool? Spoiler { get; set; }

    [StringLength(10)]
    public string? Language { get; set; }
}
