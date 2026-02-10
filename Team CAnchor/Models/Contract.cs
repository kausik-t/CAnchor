namespace Team_CAnchor.Models
{
    public class Contract
    {
        public int ContractId { get; set; }
        public string? ContractNumber { get; set; }

        // RECTIFIED: Must be lowercase 'u' to fix the CS1061 error in the controller
        public int userId { get; set; }

        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime? SubmittedOn { get; set; }
        public string Status { get; set; }
        public double Version { get; set; }
        public string? ClientName { get; set; }

        public string? Requirements { get; set; }

        public string? DraftBody { get; set; }

        public string? TerminationReason { get; set; }
    }
}