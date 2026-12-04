using FinnyApp.DAL.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinnyApp.DAL.Database.Configurations
{
    public class ChildConfiguration : IEntityTypeConfiguration<Child>
    {
        public void Configure(EntityTypeBuilder<Child> builder)
        {
            builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
            builder.Property(c => c.PIN).HasMaxLength(500).IsRequired();
            builder.Property(c => c.Finnies).HasDefaultValue(0);

            builder.HasOne(c => c.Parent)
                .WithMany()
                .HasForeignKey(c => c.ParentID)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
