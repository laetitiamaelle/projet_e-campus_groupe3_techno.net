using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using eCampus.Core.Entities.M0;
using eCampus.Core.Entities.M5;

namespace eCampus.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<Utilisateur, Role, string>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // --- Module M0 : Noyau & Securite ---
    public DbSet<SuperAdministrateur> SuperAdministrateurs => Set<SuperAdministrateur>();
    public DbSet<Administrateur> Administrateurs => Set<Administrateur>();
    public DbSet<ResponsablePedagogique> ResponsablesPedagogiques => Set<ResponsablePedagogique>();
    public DbSet<Enseignant> Enseignants => Set<Enseignant>();
    public DbSet<Etudiant> Etudiants => Set<Etudiant>();
    public DbSet<Parent> Parents => Set<Parent>();

    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<Etablissement> Etablissements => Set<Etablissement>();
    public DbSet<AnneeAcademique> AnneesAcademiques => Set<AnneeAcademique>();
    public DbSet<Filiere> Filieres => Set<Filiere>();
    public DbSet<Niveau> Niveaux => Set<Niveau>();
    public DbSet<Classe> Classes => Set<Classe>();
    public DbSet<Matiere> Matieres => Set<Matiere>();
    public DbSet<Salle> Salles => Set<Salle>();

    public DbSet<Inscription> Inscriptions => Set<Inscription>();
    public DbSet<DesignationDelegue> DesignationsDelegue => Set<DesignationDelegue>();
    public DbSet<LienParental> LiensParentaux => Set<LienParental>();

    // --- Module M5 : E-Babillard ---
    public DbSet<Publication> Publications => Set<Publication>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<CibleDiffusion> CiblesDiffusion => Set<CibleDiffusion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}