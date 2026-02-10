namespace Team_CAnchor.Models

{
    public class RenewalAlertViewModel
    {
        public int ContractId { get; set; } // Add this line
        public string ContractNumber { get; set; }
        public string ClientName { get; set; }
        public DateTime ExpiryDate { get; set; }
        public string AlertStatus { get; set; }
        public int DaysRemaining => (ExpiryDate - DateTime.Now).Days;
    }

}
