using eCampus.Web.Services;

namespace eCampus.Tests;

public class ImportRulesTests
{
    [Fact]
    public void ParseCsvLine_HandlesQuotesAndCommas()
    {
        var line = "Nom,\"Prenom,Compose\",email@test.local";
        var cols = ImportComptesService.ParseCsvLine_ForTest(line);

        Assert.Equal(new[] { "Nom", "Prenom,Compose", "email@test.local" }, cols);
    }

    [Theory]
    [InlineData("bad-email", false)]
    [InlineData("user@test.local", true)]
    public void IsValidEmail_Works(string email, bool expected)
    {
        Assert.Equal(expected, ImportComptesService.IsValidEmail_ForTest(email));
    }

    [Fact]
    public void RoleAllowed_OnlyExpectedRoles()
    {
        Assert.True(ImportComptesService.IsRoleAutorise_ForTest("Enseignant"));
        Assert.True(ImportComptesService.IsRoleAutorise_ForTest("Etudiant"));
        Assert.True(ImportComptesService.IsRoleAutorise_ForTest("ResponsablePedagogique"));
        Assert.False(ImportComptesService.IsRoleAutorise_ForTest("Administrateur"));
        Assert.False(ImportComptesService.IsRoleAutorise_ForTest("SuperAdministrateur"));
    }
}
