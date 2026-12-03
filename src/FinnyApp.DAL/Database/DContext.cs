using FinnyApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.DAL.Database
{
    public class DContext : DbContext
    {
        public DbSet<Parent> ParentTable { get; set; }
        public DbSet<Child> ChildTable { get; set; }
        public DbSet<Goal> GoalTable { get; set; }
        public DbSet<Reward> RewardTable { get; set; }
        public DbSet<Tasks> TaskTable { get; set; }
        public DbSet<ChildGoalProgress> ChildGoalProgressTable { get; set; }
        public DbSet<ChildRewardSelection> ChildRewardSelectionTable { get; set; }
        public DbSet<ChildTaskProgress> ChildTaskProgressTable { get; set; }
        public DbSet<FinniesTransaction> FinniesTransactionTable { get; set; }
        public DbSet<Jar> JarTable { get; set; }
        public DbSet<Asset> AssetTable { get; set; }
        public DbSet<Holding> HoldingTable { get; set; }

        public DContext(DbContextOptions<DContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(DContext).Assembly);
        }
    }
}
