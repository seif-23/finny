using FinnyApp.DAL.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.DAL.Database
{
    public class DataContext: DbContext
    {
        public DbSet<Parent> ParentTable { get; set; }
        public DbSet<Child> ChildTable { get; set; }
        public DbSet<Goal> GoalTable { get; set; }
        public DbSet<Reward> RewardTable { get; set; }
        public DbSet<Entities.Task> TaskTable { get; set; }
        public DbSet<ChildGoalProgress> ChildGoalProgressTable { get; set; }
        public DbSet<ChildRewardSelection> ChildRewardSelectionTable { get; set; }
        public DbSet<ChildTaskProgress> ChildTaskProgressTable { get; set; }

        public DataContext(DbContextOptions<DataContext> options) : base(options)
        {

        }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(DataContext).Assembly);
        }
    }
}
