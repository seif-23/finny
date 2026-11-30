using FinnyApp.DAL.Entities;

namespace FinnyApp.Web.Models.ModelViews
{
    public class ChildDashboardViewModel
    {
        public required Child Child { get; set; }
        public int AssignedCount { get; set; }
        public int PendingApprovalCount { get; set; }
        public int ApprovedCount { get; set; }
        public List<FinniesTransaction> RecentTransactions { get; set; } = [];
    }
}
