using System.Collections.Generic;

namespace Team_CAnchor.Models
{
    public class AdminDashboardViewModel
    {
        public int TotalContracts { get; set; }
        public int PendingReviews { get; set; }
        public int ExpiryAlerts { get; set; }
        public int ActiveClients { get; set; }

        // This list holds the actual contract data for the table
        public List<Contract> RecentContracts { get; set; } = new List<Contract>();
    }
}