using System.ComponentModel.DataAnnotations;

namespace AutoTJ.DTOs.Users;

public class UpdateProfileDto
{
    [Required, StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required, Phone]
    public string PhoneNumber { get; set; } = string.Empty;
}
