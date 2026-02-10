using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Team_CAnchor.Models.Data;

namespace Team_CAnchor.Models
{
    public class Version
    {
        [Key]
        public int VersionID { get; set; }

        [Required]
        public int ContractId { get; set; }

        [Required]
        public int UserId { get; set; }

        // CHANGED: Using decimal for high-precision versioning (1.0, 2.0, etc.)
        [Required]
        [Column(TypeName = "decimal(18, 1)")]
        public decimal VersionNumber { get; set; }

        public string ChangeSummary { get; set; }

        [ForeignKey("ContractId")]
        public virtual Contract Contract { get; set; }

        [ForeignKey("UserId")]
        public virtual User User { get; set; }
    }
}