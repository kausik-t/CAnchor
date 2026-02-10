using System.ComponentModel.DataAnnotations;
namespace Team_CAnchor.Models.Data;

public class User

{

    [Key]
    public int userId { get; set; }

    [Required, StringLength(50)]

    public string CompanyName { get; set; }

    [Required, StringLength(50)]

    public string Username { get; set; }

    [Required, StringLength(255)]

    public string Password { get; set; }

    [Required, StringLength(100)]

    public string Email { get; set; }

    [Required]

    public string Role { get; set; } // Admin / Client / Approver

    public DateTime CreatedDate { get; set; } = DateTime.Now;


}

