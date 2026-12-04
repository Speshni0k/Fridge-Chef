using System.ComponentModel.DataAnnotations;

namespace Fridge_Chef.DTOs.Account
{
    public class ForgotPasswordDto
    {
        [Required, EmailAddress, MaxLength(256)]
        public string Email { get; set; } = "";
    }
}
