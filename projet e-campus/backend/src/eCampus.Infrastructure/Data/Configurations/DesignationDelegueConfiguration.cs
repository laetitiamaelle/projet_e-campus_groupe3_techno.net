using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using eCampus.Core.Entities.M0;

namespace eCampus.Infrastructure.Data.Configurations;

public class DesignationDelegueConfiguration : IEntityTypeConfiguration<DesignationDelegue>
{
    public void Configure(EntityTypeBuilder<DesignationDelegue> builder)
    {
        builder.HasKey(d => d.Id);

        builder.HasOne(d => d.Etudiant)
            .WithMany(e => e.DesignationsDelegue)
            .HasForeignKey(d => d.EtudiantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Classe)
            .WithMany()
            .HasForeignKey(d => d.ClasseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.DesignePar)
            .WithMany()
            .HasForeignKey(d => d.DesigneParId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}