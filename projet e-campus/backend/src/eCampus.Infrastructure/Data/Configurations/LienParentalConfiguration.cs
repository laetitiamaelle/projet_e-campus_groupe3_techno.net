using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using eCampus.Core.Entities.M0;

namespace eCampus.Infrastructure.Data.Configurations;

public class LienParentalConfiguration : IEntityTypeConfiguration<LienParental>
{
    public void Configure(EntityTypeBuilder<LienParental> builder)
    {
        builder.HasKey(l => l.Id);

        builder.Property(l => l.NomParent)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(l => l.EmailParent)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(l => l.TelephoneParent)
            .HasMaxLength(20);

        builder.Property(l => l.Jeton)
            .HasMaxLength(512);

        builder.HasOne(l => l.Etudiant)
            .WithMany(e => e.LiensParentaux)
            .HasForeignKey(l => l.EtudiantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.Parent)
            .WithMany(p => p.LiensParentaux)
            .HasForeignKey(l => l.ParentId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}