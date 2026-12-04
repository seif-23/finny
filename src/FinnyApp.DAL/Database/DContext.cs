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
        public DbSet<ChildBadge> ChildBadgeTable { get; set; }
        public DbSet<AssetPriceHistory> AssetPriceHistoryTable { get; set; }


        public DContext(DbContextOptions<DContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(DContext).Assembly);
            modelBuilder.Entity<ChildGoalProgress>()
                .HasIndex(progress => new { progress.ChildID, progress.GoalID })
                .IsUnique();
            modelBuilder.Entity<ChildBadge>()
                .Property(badge => badge.Code)
                .HasMaxLength(50)
                .IsRequired();
            modelBuilder.Entity<ChildBadge>()
                .HasIndex(badge => new { badge.ChildID, badge.Code })
                .IsUnique();
            modelBuilder.Entity<Asset>()
                .Property(asset => asset.Price)
                .HasPrecision(18, 2);
            modelBuilder.Entity<Asset>()
                .Property(asset => asset.RiskLevel)
                .HasPrecision(18, 2);
            modelBuilder.Entity<AssetPriceHistory>()
                .Property(history => history.Price)
                .HasPrecision(18, 2);
            modelBuilder.Entity<AssetPriceHistory>()
                .HasIndex(history => new { history.AssetID, history.RecordedAt });
            modelBuilder.Entity<Holding>()
                .Property(holding => holding.Quantity)
                .HasPrecision(18, 4);
            modelBuilder.Entity<Holding>()
                .Property(holding => holding.AverageCost)
                .HasPrecision(18, 4);
            modelBuilder.Entity<Holding>()
                .HasIndex(holding => new { holding.ChildID, holding.AssetID })
                .IsUnique();
        }
    }
}
