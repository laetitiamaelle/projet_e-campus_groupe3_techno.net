using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCampus.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEtablissementSuspensionFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DateSuspension",
                table: "Etablissements",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotifSuspension",
                table: "Etablissements",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Statut",
                table: "Etablissements",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DateSuspension",
                table: "Etablissements");

            migrationBuilder.DropColumn(
                name: "MotifSuspension",
                table: "Etablissements");

            migrationBuilder.DropColumn(
                name: "Statut",
                table: "Etablissements");
        }
    }
}
