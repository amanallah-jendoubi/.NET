using Microsoft.AspNetCore.Identity;

namespace tp_git.Models;

public class ApplicationUser : IdentityUser
{
    public string City { get; set; } = string.Empty;

    public int? CustomerId { get; set; }
}
