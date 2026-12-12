using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCampus.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReferentielsParAnnee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AnneeAcademiqueId",
                table: "Salles",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AnneeAcademiqueId",
                table: "Niveaux",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AnneeAcademiqueId",
                table: "Matieres",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AnneeAcademiqueId",
                table: "Filieres",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Salles_AnneeAcademiqueId",
                table: "Salles",
                column: "AnneeAcademiqueId");

            migrationBuilder.CreateIndex(
                name: "IX_Niveaux_AnneeAcademiqueId",
                table: "Niveaux",
                column: "AnneeAcademiqueId");

            migrationBuilder.CreateIndex(
                name: "IX_Matieres_AnneeAcademiqueId",
                table: "Matieres",
                column: "AnneeAcademiqueId");

            migrationBuilder.CreateIndex(
                name: "IX_Filieres_AnneeAcademiqueId",
                table: "Filieres",
                column: "AnneeAcademiqueId");

            migrationBuilder.AddForeignKey(
                name: "FK_Filieres_AnneesAcademiques_AnneeAcademiqueId",
                table: "Filieres",
                column: "AnneeAcademiqueId",
                principalTable: "AnneesAcademiques",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Matieres_AnneesAcademiques_AnneeAcademiqueId",
                table: "Matieres",
                column: "AnneeAcademiqueId",
                principalTable: "AnneesAcademiques",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Niveaux_AnneesAcademiques_AnneeAcademiqueId",
                table: "Niveaux",
                column: "AnneeAcademiqueId",
                principalTable: "AnneesAcademiques",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Salles_AnneesAcademiques_AnneeAcademiqueId",
                table: "Salles",
                column: "AnneeAcademiqueId",
                principalTable: "AnneesAcademiques",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Filieres_AnneesAcademiques_AnneeAcademiqueId",
                table: "Filieres");

            migrationBuilder.DropForeignKey(
                name: "FK_Matieres_AnneesAcademiques_AnneeAcademiqueId",
                table: "Matieres");

            migrationBuilder.DropForeignKey(
                name: "FK_Niveaux_AnneesAcademiques_AnneeAcademiqueId",
                table: "Niveaux");

            migrationBuilder.DropForeignKey(
                name: "FK_Salles_AnneesAcademiques_AnneeAcademiqueId",
                table: "Salles");

            migrationBuilder.DropIndex(
                name: "IX_Salles_AnneeAcademiqueId",
                table: "Salles");

            migrationBuilder.DropIndex(
                name: "IX_Niveaux_AnneeAcademiqueId",
                table: "Niveaux");

            migrationBuilder.DropIndex(
                name: "IX_Matieres_AnneeAcademiqueId",
                table: "Matieres");

            migrationBuilder.DropIndex(
                name: "IX_Filieres_AnneeAcademiqueId",
                table: "Filieres");

            migrationBuilder.DropColumn(
                name: "AnneeAcademiqueId",
                table: "Salles");

            migrationBuilder.DropColumn(
                name: "AnneeAcademiqueId",
                table: "Niveaux");

            migrationBuilder.DropColumn(
                name: "AnneeAcademiqueId",
                table: "Matieres");

            migrationBuilder.DropColumn(
                name: "AnneeAcademiqueId",
                table: "Filieres");
        }
    }
}
