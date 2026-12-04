using System.ComponentModel.DataAnnotations;

namespace Fridge_Chef.DTOs.Account
{
    public class LoginDto
    {
        [Required, EmailAddress, MaxLength(256)]
        public string Email { get; set; } = "";

        [Required, DataType(DataType.Password), MaxLength(256)]
        public string Password { get; set; } = "";

        [Display(Name = "Remember me?")]
        public bool RememberMe { get; set; }
    }
}
