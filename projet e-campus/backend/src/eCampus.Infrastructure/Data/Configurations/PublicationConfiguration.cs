using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using eCampus.Core.Entities.M5;

namespace eCampus.Infrastructure.Data.Configurations;

public class PublicationConfiguration : IEntityTypeConfiguration<Publication>
{
    public void Configure(EntityTypeBuilder<Publication> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Titre)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.Description)
            .HasMaxLength(2000);

        builder.HasOne(p => p.Auteur)
            .WithMany()
            .HasForeignKey(p => p.AuteurId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Documents)
            .WithOne(d => d.Publication)
            .HasForeignKey(d => d.PublicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.Cibles)
            .WithOne(c => c.Publication)
            .HasForeignKey(c => c.PublicationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
