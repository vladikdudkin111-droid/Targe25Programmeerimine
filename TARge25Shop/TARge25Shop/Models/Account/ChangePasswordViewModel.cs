using System.ComponentModel.DataAnnotations;

namespace TARge25Shop.Models.Account
{
    // Mudel sisselogitud kasutaja parooli muutmiseks.
    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Sisesta praegune parool.")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Sisesta uus parool.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kinnita uus parool.")]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Uued paroolid ei ühti.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
