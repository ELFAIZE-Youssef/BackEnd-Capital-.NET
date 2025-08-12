using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraMicroService.Migrations
{
    /// <inheritdoc />
    public partial class Cra : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Crats",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AffectationId = table.Column<long>(type: "bigint", nullable: false),
                    Mois = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NombreJours = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Crats", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Crats");
        }
    }
}
