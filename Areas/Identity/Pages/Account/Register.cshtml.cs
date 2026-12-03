using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ServiceDesk.Data.Models;
using ServiceDesk.Services.Interfaces;
using static ServiceDesk.Common.RoleConstants;
using static ServiceDesk.Common.ValidationConstants;

namespace ServiceDesk.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel : PageModel
{
    private readonly UserManager<ApplicationUser> userManager;
    private readonly SignInManager<ApplicationUser> signInManager;
    private readonly ICustomerService customerService;

    public RegisterModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ICustomerService customerService)
    {
        this.userManager = userManager;
        this.signInManager = signInManager;
        this.customerService = customerService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Името е задължително.")]
        [StringLength(UserFullNameMaxLength, MinimumLength = UserFullNameMinLength,
        ErrorMessage = "Името трябва да е между {2} и {1} символа.")]
        public string FullName { get; set; } = null!;

        [Required(ErrorMessage = "Имейлът е задължителен.")]
        [EmailAddress(ErrorMessage = "Невалиден имейл адрес.")]
        [StringLength(EmailMaxLength, ErrorMessage = "Имейлът не може да е по-дълъг от {1} символа.")]
        public string Email { get; set; } = null!;

        [Required(ErrorMessage = "Телефонът е задължителен.")]
        [StringLength(PhoneNumberMaxLength, MinimumLength = PhoneNumberMinLength,
        ErrorMessage = "Телефонът трябва да е между {2} и {1} символа.")]
        [Phone(ErrorMessage = "Невалиден телефонен номер.")]
        public string PhoneNumber { get; set; } = null!;

        [Required(ErrorMessage = "Паролата е задължителна.")]
        [StringLength(PasswordMaxLength, MinimumLength = PasswordMinLength,
        ErrorMessage = "Паролата трябва да е между {2} и {1} символа.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = null!;

        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Паролите не съвпадат.")]
        public string ConfirmPassword { get; set; } = null!;
    }

    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            FullName = Input.FullName.Trim()
        };

        var result = await userManager.CreateAsync(user, Input.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        // Every new account is a customer; administrators are created only by the seeder
        await userManager.AddToRoleAsync(user, UserRoleName);

        // The customer profile links the account to its devices and service requests
        await customerService.CreateForUserAsync(user.Id, user.FullName, Input.PhoneNumber.Trim(), Input.Email);

        await signInManager.SignInAsync(user, isPersistent: false);

        return LocalRedirect(ReturnUrl);
    }
}