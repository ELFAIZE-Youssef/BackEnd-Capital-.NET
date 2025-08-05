using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ContratMS.Migrations
{
    /// <inheritdoc />
    public partial class AddDateFieldsToContrat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Contrats_ClientProfil_ClientProfilId",
                table: "Contrats");

            migrationBuilder.DropTable(
                name: "ClientProfil");

            migrationBuilder.DropIndex(
                name: "IX_Contrats_ClientProfilId",
                table: "Contrats");

            migrationBuilder.AddColumn<DateTime>(
                name: "DateDebut",
                table: "Contrats",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "DateFin",
                table: "Contrats",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DateDebut",
                table: "Contrats");

            migrationBuilder.DropColumn(
                name: "DateFin",
                table: "Contrats");

            migrationBuilder.CreateTable(
                name: "ClientProfil",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClientId = table.Column<int>(type: "int", nullable: false),
                    DateDebut = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DateFin = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProfilId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClientProfil", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Contrats_ClientProfilId",
                table: "Contrats",
                column: "ClientProfilId");

            migrationBuilder.AddForeignKey(
                name: "FK_Contrats_ClientProfil_ClientProfilId",
                table: "Contrats",
                column: "ClientProfilId",
                principalTable: "ClientProfil",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
