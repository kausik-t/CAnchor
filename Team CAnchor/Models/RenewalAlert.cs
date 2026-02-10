using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Team_CAnchor.Models
{
    [Table("RenewalAlert")] // Map to the singular table name
    public class RenewalAlert
    {
        [Key] // This fixes the 'requires a primary key' exception
        public int alertId { get; set; }

        public int contractId { get; set; }

        [Required]
        public string contractNumber { get; set; }

        [Required]
        public DateTime alertDate { get; set; }

        public string status { get; set; }

        public int? versionID { get; set; }

        [ForeignKey("contractId")]
        public virtual Contract Contract { get; set; }
    }
}