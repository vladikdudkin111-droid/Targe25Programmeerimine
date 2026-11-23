using System.ComponentModel.DataAnnotations;

namespace TARge25Shop.Models.Account
{
    public class ResetPasswordViewModel
    {
        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Token { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Paroolid ei ühti")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}