using System.ComponentModel.DataAnnotations;
using eCampus.Core.Enums;

namespace eCampus.Web.Models;

public class DashboardViewModel
{
    public string Prenom { get; set; } = "";
    public int EtablissementsCount { get; set; }
    public int UtilisateursActifsCount { get; set; }
    public int UtilisateursTotalCount { get; set; }
    public int ComptesInactifsCount { get; set; }
    public int AdminsCount { get; set; }
    public List<EtablissementListItemVm> Recents { get; set; } = new();
    public List<DayActivityVm> Activite7Jours { get; set; } = new();
}

public class DayActivityVm
{
    public string Label { get; set; } = "";
    public int Count { get; set; }
}

public class EtablissementListItemVm
{
    public int Id { get; set; }
    public string Nom { get; set; } = "";
    public string? Adresse { get; set; }
    public string? Email { get; set; }
    public string? Telephone { get; set; }
    public string? Administrateur { get; set; }
    public bool EstActif { get; set; } = true;
    public int UtilisateursCount { get; set; }
}

public class EtablissementsPageViewModel
{
    public string? Query { get; set; }
    public List<EtablissementListItemVm> Etablissements { get; set; } = new();
    public CreateEtablissementVm Create { get; set; } = new();
    public EditEtablissementVm Edit { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
    public bool ShowCreateForm { get; set; }
    public bool ShowEditForm { get; set; }
    public int ActifsCount { get; set; }
    public int InactifsCount { get; set; }
}

public class CreateEtablissementVm
{
    [Required(ErrorMessage = "Le nom de l'établissement est requis.")]
    public string Nom { get; set; } = "";
    public string? Adresse { get; set; }
    public string? Telephone { get; set; }
    [EmailAddress(ErrorMessage = "Email invalide.")]
    public string? Email { get; set; }
}

public class EditEtablissementVm
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Le nom de l'établissement est requis.")]
    public string Nom { get; set; } = "";
    public string? Adresse { get; set; }
    public string? Telephone { get; set; }
    [EmailAddress(ErrorMessage = "Email invalide.")]
    public string? Email { get; set; }
}

public class AdminListItemVm
{
    public string Id { get; set; } = "";
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public string NomComplet => $"{Prenom} {Nom}".Trim();
    public string Email { get; set; } = "";
    public string? Telephone { get; set; }
    public int EtablissementId { get; set; }
    public string EtablissementNom { get; set; } = "";
    public StatutCompte Statut { get; set; }
}

public class AdminsPageViewModel
{
    public string? Query { get; set; }
    public List<AdminListItemVm> Admins { get; set; } = new();
    public List<EtablissementOptionVm> EtablissementOptions { get; set; } = new();
    public List<EtablissementOptionVm> CreateEtablissementOptions { get; set; } = new();
    public List<EtablissementOptionVm> EditEtablissementOptions { get; set; } = new();
    public CreateAdminVm CreateAdmin { get; set; } = new();
    public EditAdminVm EditAdmin { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
    public bool ShowCreateForm { get; set; }
    public bool ShowEditForm { get; set; }
    public int ActifsCount { get; set; }
    public int InactifsCount { get; set; }
}

public class EtablissementOptionVm
{
    public int Id { get; set; }
    public string Nom { get; set; } = "";
}

public class CreateAdminVm
{
    [Required(ErrorMessage = "Le nom est requis.")]
    public string Nom { get; set; } = "";

    [Required(ErrorMessage = "Le prénom est requis.")]
    public string Prenom { get; set; } = "";

    [Required(ErrorMessage = "L'email est requis.")]
    [EmailAddress(ErrorMessage = "Email invalide.")]
    public string Email { get; set; } = "";

    public string? Telephone { get; set; }

    [Required(ErrorMessage = "Veuillez sélectionner un établissement.")]
    public int? EtablissementId { get; set; }
}

public class EditAdminVm
{
    public string Id { get; set; } = "";

    [Required(ErrorMessage = "Le nom est requis.")]
    public string Nom { get; set; } = "";

    [Required(ErrorMessage = "Le prénom est requis.")]
    public string Prenom { get; set; } = "";

    [Required(ErrorMessage = "L'email est requis.")]
    [EmailAddress(ErrorMessage = "Email invalide.")]
    public string Email { get; set; } = "";

    public string? Telephone { get; set; }

    [Required(ErrorMessage = "Veuillez sélectionner un établissement.")]
    public int? EtablissementId { get; set; }
}
