using FinnyApp.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinnyApp.DAL.Database.Configurations
{
    public class JarConfiguration : IEntityTypeConfiguration<Jar>
    {
        public void Configure(EntityTypeBuilder<Jar> builder)
        {
            builder.HasKey(j => j.ID);

            // Each child can have only one jar of each type.
            builder.HasIndex(j => new { j.ChildID, j.Type }).IsUnique();

            builder.HasOne(j => j.Child)
                .WithMany(c => c.Jars)
                .HasForeignKey(j => j.ChildID)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
