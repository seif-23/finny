namespace FinnyApp.Web.Models.ModelViews
{
    public class JarSettingsViewModel
    {
        public List<ChildJarSettingsViewModel> Children { get; set; } = [];
    }

    public class ChildJarSettingsViewModel
    {
        public int ChildId { get; set; }
        public string ChildName { get; set; } = string.Empty;
        public int SavePercentage { get; set; }
        public int SpendPercentage { get; set; }
        public int GivePercentage { get; set; }
        public int InvestPercentage { get; set; }
    }
}