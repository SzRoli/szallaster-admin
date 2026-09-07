using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Az email kötelező.")]
    [EmailAddress(ErrorMessage = "Érvénytelen email cím.")]
    [MaxLength(256)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Név / szállás neve")]
    [MaxLength(200)]
    public string? DisplayName { get; set; }

    [Required(ErrorMessage = "A jelszó kötelező.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "A jelszó legalább 8 karakter legyen.")]
    [DataType(DataType.Password)]
    [Display(Name = "Jelszó")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "A jelszó megerősítése kötelező.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "A két jelszó nem egyezik.")]
    [Display(Name = "Jelszó újra")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Az email kötelező.")]
    [EmailAddress(ErrorMessage = "Érvénytelen email cím.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "A jelszó kötelező.")]
    [DataType(DataType.Password)]
    [Display(Name = "Jelszó")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Maradjak bejelentkezve")]
    public bool RememberMe { get; set; } = true;
}
