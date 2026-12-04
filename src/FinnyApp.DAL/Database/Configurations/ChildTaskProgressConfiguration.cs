using FinnyApp.DAL.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinnyApp.DAL.Database.Configurations
{
    public class ChildTaskProgressConfiguration : IEntityTypeConfiguration<ChildTaskProgress>
    {
        public void Configure(EntityTypeBuilder<ChildTaskProgress> builder)
        {
            builder.HasIndex(p => new { p.TaskID, p.ChildID }).IsUnique();
        }
    }
}