using System.ComponentModel.DataAnnotations;

namespace Fridge_Chef.DTOs.Account
{
    public class EnableAuthenticatorDto
    {
        [Required, StringLength(9, MinimumLength = 6)]
        [Display(Name = "Verification code")]
        public string Code { get; set; } = "";
    }
}
