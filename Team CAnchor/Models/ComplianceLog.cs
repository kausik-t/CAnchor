using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Team_CAnchor.Models
{
    [Table("ComplianceLogs")]
    public class ComplianceLog
    {
        [Key]
        public int LogId { get; set; }

        [Required]
        [StringLength(50)]
        public string ContractNumber { get; set; }

        [Required]
        [StringLength(50)]
        public string Username { get; set; }

        [StringLength(20)]
        public string Role { get; set; }

        [Required]
        [StringLength(50)]
        public string ActionPerformed { get; set; }

        [Column("checkDate")]
        public DateTime CheckDate { get; set; } = DateTime.Now;

        public string Remarks { get; set; }
    }
}