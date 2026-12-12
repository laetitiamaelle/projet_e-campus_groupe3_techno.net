using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCampus.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPublicationDateFin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DateFin",
                table: "Publications",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DateFin",
                table: "Publications");
        }
    }
}
