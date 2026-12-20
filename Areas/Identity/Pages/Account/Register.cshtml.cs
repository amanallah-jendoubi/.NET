using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using tp_git.Models;
using tp_git.Services;

namespace tp_git.Areas.Identity.Pages.Account;

[AllowAnonymous]
public sealed class RegisterModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ICustomerService customerService,
    ILogger<RegisterModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
        if (!ModelState.IsValid)
            return Page();

        var customer = await customerService.AddAsync(new Customer
        {
            Name = Input.Name?.Trim() is { Length: > 0 } name ? name : Input.Email,
            Email = Input.Email,
            MembershipTypeId = 1
        });

        var user = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            City = Input.City.Trim(),
            CustomerId = customer.Id
        };

        IdentityResult createResult;
        try
        {
            createResult = await userManager.CreateAsync(user, Input.Password);
        }
        catch (DbUpdateException exception)
        {
            await CompensateCustomerAsync(customer.Id);
            logger.LogError(exception, "Identity account creation failed after creating customer {CustomerId}.", customer.Id);
            ModelState.AddModelError(string.Empty, "L'inscription a échoué. Veuillez réessayer.");
            return Page();
        }

        if (!createResult.Succeeded)
        {
            await CompensateCustomerAsync(customer.Id);
            AddErrors(createResult);
            return Page();
        }

        var roleResult = await userManager.AddToRoleAsync(user, "Customer");
        if (!roleResult.Succeeded)
        {
            var userRemoval = await userManager.DeleteAsync(user);
            if (!userRemoval.Succeeded)
                logger.LogCritical(
                    "Could not remove user {UserId} after role assignment failed: {Errors}",
                    user.Id,
                    string.Join("; ", userRemoval.Errors.Select(error => error.Description)));
            await CompensateCustomerAsync(customer.Id);
            AddErrors(roleResult);
            return Page();
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        if (string.IsNullOrEmpty(ReturnUrl))
            return Redirect("/");

        return LocalRedirect(ReturnUrl);
    }

    private async Task CompensateCustomerAsync(int customerId)
    {
        if (!await customerService.DeleteAsync(customerId))
            logger.LogCritical(
                "Could not remove orphan customer {CustomerId} after registration failed.",
                customerId);
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }

    public sealed class InputModel
    {
        [Required]
        [EmailAddress]
        [Display(Name = "Adresse e-mail")]
        public string Email { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Nom (facultatif)")]
        public string? Name { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Ville")]
        public string City { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        [DataType(DataType.Password)]
        [Display(Name = "Mot de passe")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirmer le mot de passe")]
        [Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
