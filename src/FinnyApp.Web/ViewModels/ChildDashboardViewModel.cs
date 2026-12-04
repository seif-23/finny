using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ModelViews
{
    public class ChildDashboardViewModel
    {
        public required Child Child { get; set; }
        public int AssignedCount { get; set; }
        public int PendingApprovalCount { get; set; }
        public int ApprovedCount { get; set; }
        public required IReadOnlyList<Jar> Jars { get; set; }
        public required IReadOnlyList<ChildBadge> Badges { get; set; }
        public decimal InvestmentValue { get; set; }
        public decimal InvestmentProfitLoss { get; set; }
        public List<FinniesTransaction> RecentTransactions { get; set; } = [];
    }
}
