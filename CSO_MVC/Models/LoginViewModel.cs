using System.ComponentModel.DataAnnotations;

namespace CSO_MVC.Models;

public sealed class LoginViewModel
{
    [Required]
    [Display(Name = "User name")]
    public string Username { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}
