using FinnyApp.DAL.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinnyApp.DAL.Database.Configurations
{
    public class FinniesTransactionConfiguration : IEntityTypeConfiguration<FinniesTransaction>
    {
        public void Configure(EntityTypeBuilder<FinniesTransaction> builder)
        {
            builder.Property(t => t.Description).HasMaxLength(300).IsRequired();

            builder.HasOne(t => t.Child)
                .WithMany()
                .HasForeignKey(t => t.ChildID)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(t => t.Task)
                .WithMany()
                .HasForeignKey(t => t.TaskID)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
