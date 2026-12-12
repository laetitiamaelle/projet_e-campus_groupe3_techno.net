using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using eCampus.Core.Entities.M0;

namespace eCampus.Infrastructure.Data.Configurations;

public class InscriptionConfiguration : IEntityTypeConfiguration<Inscription>
{
    public void Configure(EntityTypeBuilder<Inscription> builder)
    {
        builder.HasKey(i => i.Id);

        builder.HasOne(i => i.Etudiant)
            .WithMany(e => e.Inscriptions)
            .HasForeignKey(i => i.EtudiantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Classe)
            .WithMany()
            .HasForeignKey(i => i.ClasseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.AnneeAcademique)
            .WithMany()
            .HasForeignKey(i => i.AnneeAcademiqueId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}