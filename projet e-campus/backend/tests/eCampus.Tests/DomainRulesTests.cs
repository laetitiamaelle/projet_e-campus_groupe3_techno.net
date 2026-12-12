using eCampus.Core.Enums;

namespace eCampus.Tests;

public class DomainRulesTests
{
    [Fact]
    public void StatutCompte_HasExpectedValues()
    {
        Assert.Equal(0, (int)StatutCompte.EN_ATTENTE_ACTIVATION);
        Assert.Equal(1, (int)StatutCompte.ACTIF);
        Assert.Equal(2, (int)StatutCompte.DESACTIVE);
    }

    [Fact]
    public void StatutAnnee_FollowsWorkflow()
    {
        Assert.Equal("CREEE", StatutAnnee.CREEE.ToString());
        Assert.Equal("OUVERTE", StatutAnnee.OUVERTE.ToString());
        Assert.Equal("CLOTUREE", StatutAnnee.CLOTUREE.ToString());
    }

    [Fact]
    public void StatutUtilisateur_DefaultIsEnAttenteActivation()
    {
        var e = new eCampus.Core.Entities.M0.Etudiant();
        Assert.Equal(StatutCompte.EN_ATTENTE_ACTIVATION, e.Statut);
        Assert.True(e.DoitChangerMotDePasse);
    }
}