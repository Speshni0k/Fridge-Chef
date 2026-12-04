using System.ComponentModel.DataAnnotations;

namespace Fridge_Chef.DTOs.Account
{
    public class ResetPasswordDto
    {
        [Required] public string UserId { get; set; } = "";
        [Required] public string Code { get; set; } = "";

        [Required, StringLength(100, MinimumLength = 8, ErrorMessage = "Use at least 8 characters.")]
        [DataType(DataType.Password), Display(Name = "New password")]
        public string Password { get; set; } = "";

        [DataType(DataType.Password), Display(Name = "Repeat new password")]
        [Compare(nameof(Password), ErrorMessage = "The passwords don't match.")]
        public string ConfirmPassword { get; set; } = "";
    }
}
