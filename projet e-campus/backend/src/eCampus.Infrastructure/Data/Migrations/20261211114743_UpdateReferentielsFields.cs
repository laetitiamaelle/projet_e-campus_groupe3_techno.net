using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCampus.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateReferentielsFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Batiment",
                table: "Salles",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Equipement",
                table: "Salles",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Libelle",
                table: "Salles",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "Salles",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Cycle",
                table: "Niveaux",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Niveaux",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Matieres",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VolumeHoraire",
                table: "Matieres",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Filieres",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DureeAnnees",
                table: "Filieres",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResponsableId",
                table: "Filieres",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EffectifPrevu",
                table: "Classes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SallePrincipaleId",
                table: "Classes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Filieres_ResponsableId",
                table: "Filieres",
                column: "ResponsableId");

            migrationBuilder.CreateIndex(
                name: "IX_Classes_SallePrincipaleId",
                table: "Classes",
                column: "SallePrincipaleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Classes_Salles_SallePrincipaleId",
                table: "Classes",
                column: "SallePrincipaleId",
                principalTable: "Salles",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Filieres_AspNetUsers_ResponsableId",
                table: "Filieres",
                column: "ResponsableId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Classes_Salles_SallePrincipaleId",
                table: "Classes");

            migrationBuilder.DropForeignKey(
                name: "FK_Filieres_AspNetUsers_ResponsableId",
                table: "Filieres");

            migrationBuilder.DropIndex(
                name: "IX_Filieres_ResponsableId",
                table: "Filieres");

            migrationBuilder.DropIndex(
                name: "IX_Classes_SallePrincipaleId",
                table: "Classes");

            migrationBuilder.DropColumn(
                name: "Batiment",
                table: "Salles");

            migrationBuilder.DropColumn(
                name: "Equipement",
                table: "Salles");

            migrationBuilder.DropColumn(
                name: "Libelle",
                table: "Salles");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Salles");

            migrationBuilder.DropColumn(
                name: "Cycle",
                table: "Niveaux");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Niveaux");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Matieres");

            migrationBuilder.DropColumn(
                name: "VolumeHoraire",
                table: "Matieres");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Filieres");

            migrationBuilder.DropColumn(
                name: "DureeAnnees",
                table: "Filieres");

            migrationBuilder.DropColumn(
                name: "ResponsableId",
                table: "Filieres");

            migrationBuilder.DropColumn(
                name: "EffectifPrevu",
                table: "Classes");

            migrationBuilder.DropColumn(
                name: "SallePrincipaleId",
                table: "Classes");
        }
    }
}
