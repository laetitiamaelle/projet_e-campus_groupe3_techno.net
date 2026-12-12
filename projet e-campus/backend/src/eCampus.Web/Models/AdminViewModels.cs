using System.ComponentModel.DataAnnotations;
using eCampus.Core.Enums;

namespace eCampus.Web.Models;

public class AdminDashboardVm
{
    public string Prenom { get; set; } = "";
    public string EtablissementNom { get; set; } = "";
    public int UtilisateursCount { get; set; }
    public int UtilisateursActifsCount { get; set; }
    public int ComptesInactifsCount { get; set; }
    public int ComptesEnAttenteCount { get; set; }
    public int ClassesCount { get; set; }
    public int FilieresCount { get; set; }
    public int PublicationsCount { get; set; }
    public string? AnneeOuverteLibelle { get; set; }
    public List<DayActivityVm> Activite7Jours { get; set; } = new();
}

public class AdminEtablissementVm
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Le nom est requis.")]
    public string Nom { get; set; } = "";
    public string? Adresse { get; set; }
    public string? Telephone { get; set; }
    [EmailAddress(ErrorMessage = "Email invalide.")]
    public string? Email { get; set; }
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class AdminAnneesVm
{
    public List<AnneeItemVm> Annees { get; set; } = new();
    public CreateAnneeVm Create { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
public class AnneeItemVm
{
    public int Id { get; set; }
    public string Libelle { get; set; } = "";
    public DateTime DateDebut { get; set; }
    public DateTime DateFin { get; set; }
    public StatutAnnee Statut { get; set; }
}
public class CreateAnneeVm
{
    [Required] public string Libelle { get; set; } = "";
    [Required] public DateTime DateDebut { get; set; } = DateTime.Today;
    [Required] public DateTime DateFin { get; set; } = DateTime.Today.AddMonths(9);
}

public class AdminComptesVm
{
    public List<CompteItemVm> Comptes { get; set; } = new();
    public string? Query { get; set; }
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
    public List<OptionVm> Annees { get; set; } = new();
    public string? RoleCible { get; set; }
    public int? AnneeAcademiqueId { get; set; }
    public List<string> ImportDetails { get; set; } = new();
}
public class CompteItemVm
{
    public string Id { get; set; } = "";
    public string NomComplet { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public string? Matricule { get; set; }
    public StatutCompte Statut { get; set; }
}

public class AdminReferentielsVm
{
    public List<FiliereItemVm> Filieres { get; set; } = new();
    public List<NiveauItemVm> Niveaux { get; set; } = new();
    public List<MatiereItemVm> Matieres { get; set; } = new();
    public List<SalleItemVm> Salles { get; set; } = new();
    public List<ClasseItemVm> Classes { get; set; } = new();
    public List<SimpleItemVm> Annees { get; set; } = new();
    public List<OptionVm> Responsables { get; set; } = new();
    public int? SelectedAnneeId { get; set; }
    public string? SelectedAnneeLibelle { get; set; }
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
public class SimpleItemVm { public int Id { get; set; } public string Libelle { get; set; } = ""; public string? Code { get; set; } }
public class FiliereItemVm { public int Id { get; set; } public string Code { get; set; } = ""; public string Libelle { get; set; } = ""; public string? Description { get; set; } public int? DureeAnnees { get; set; } public string? Responsable { get; set; } }
public class NiveauItemVm { public int Id { get; set; } public string Libelle { get; set; } = ""; public int Ordre { get; set; } public string? Description { get; set; } public string? Cycle { get; set; } }
public class MatiereItemVm { public int Id { get; set; } public string Code { get; set; } = ""; public string Libelle { get; set; } = ""; public int Credits { get; set; } public int VolumeHoraire { get; set; } public string? Description { get; set; } }
public class SalleItemVm { public int Id { get; set; } public string Code { get; set; } = ""; public string Libelle { get; set; } = ""; public string Type { get; set; } = ""; public int Capacite { get; set; } public string? Batiment { get; set; } public string? Equipement { get; set; } }
public class ClasseItemVm { public int Id { get; set; } public string Libelle { get; set; } = ""; public string Filiere { get; set; } = ""; public string Niveau { get; set; } = ""; public string Annee { get; set; } = ""; public int? EffectifPrevu { get; set; } public string? SallePrincipale { get; set; } }

public class AdminInscriptionsVm
{
    public List<InscriptionItemVm> Inscriptions { get; set; } = new();
    public List<OptionVm> Etudiants { get; set; } = new();
    public List<OptionVm> Classes { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
public class InscriptionItemVm { public int Id { get; set; } public string Etudiant { get; set; } = ""; public string Classe { get; set; } = ""; public string Annee { get; set; } = ""; public string Statut { get; set; } = ""; }
public class OptionVm { public string Id { get; set; } = ""; public string Label { get; set; } = ""; public int IntId { get; set; } }

public class AdminAnnoncesVm
{
    public List<AnnonceItemVm> Annonces { get; set; } = new();
    public AdminEtablissementVm? Etablissement { get; set; }
    public List<OptionVm> Classes { get; set; } = new();
    public List<OptionVm> Matieres { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
    public string? CibleFiltre { get; set; }
}
public class AnnonceItemVm {
    public int Id { get; set; }
    public string Titre { get; set; } = "";
    public string Auteur { get; set; } = "";
    public DateTime Date { get; set; }
    public DateTime? DateFin { get; set; }
    public string Contenu { get; set; } = "";
    public bool EstAuteur { get; set; }
    public List<AnnonceDocVm> Documents { get; set; } = new();
    public List<string> Cibles { get; set; } = new();
}
public class AnnonceDocVm { public int Id { get; set; } public string Nom { get; set; } = ""; public long Taille { get; set; } }
