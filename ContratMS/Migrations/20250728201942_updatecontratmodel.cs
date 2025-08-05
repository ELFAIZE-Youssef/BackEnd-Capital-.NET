using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ContratMS.Migrations
{
    /// <inheritdoc />
    public partial class updatecontratmodel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClientId",
                table: "Contrats");

            migrationBuilder.RenameColumn(
                name: "ProfilId",
                table: "Contrats",
                newName: "ClientProfilId");

            migrationBuilder.CreateTable(
                name: "ClientProfil",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProfilId = table.Column<int>(type: "int", nullable: false),
                    ClientId = table.Column<int>(type: "int", nullable: false),
                    DateDebut = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DateFin = table.Column<DateTime>(type: "datetime2", nullable: true)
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Contrats_ClientProfil_ClientProfilId",
                table: "Contrats");

            migrationBuilder.DropTable(
                name: "ClientProfil");

            migrationBuilder.DropIndex(
                name: "IX_Contrats_ClientProfilId",
                table: "Contrats");

            migrationBuilder.RenameColumn(
                name: "ClientProfilId",
                table: "Contrats",
                newName: "ProfilId");

            migrationBuilder.AddColumn<int>(
                name: "ClientId",
                table: "Contrats",
                type: "int",
                nullable: true);
        }
    }
}
