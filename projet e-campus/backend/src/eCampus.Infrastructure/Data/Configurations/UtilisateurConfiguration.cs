using eCampus.Core.Entities.M0;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace eCampus.Infrastructure.Data.Configurations;

public class UtilisateurConfiguration : IEntityTypeConfiguration<Utilisateur>
{
    public void Configure(EntityTypeBuilder<Utilisateur> builder)
    {
        builder.Property(u => u.Nom).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Prenom).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Telephone).HasMaxLength(20);

        builder.HasIndex(u => u.NormalizedEmail).IsUnique();

        builder.HasOne(u => u.Etablissement)
            .WithMany()
            .HasForeignKey(u => u.EtablissementId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasDiscriminator<string>("TypeUtilisateur")
            .HasValue<SuperAdministrateur>("SuperAdmin")
            .HasValue<Administrateur>("Admin")
            .HasValue<ResponsablePedagogique>("RespPedago")
            .HasValue<Enseignant>("Enseignant")
            .HasValue<Etudiant>("Etudiant")
            .HasValue<Parent>("Parent");
    }
}
