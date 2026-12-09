using System.ComponentModel.DataAnnotations;

namespace tp_git.Models;

public class MembershipType
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 100)]
    public int DiscountPercent { get; set; }

    public ICollection<Customer> Customers { get; set; } = new List<Customer>();
}
